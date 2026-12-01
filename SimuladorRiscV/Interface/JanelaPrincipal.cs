using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace SimuladorRiscV;

internal sealed class JanelaPrincipal : Form
{
    private static readonly Color Fundo = Color.FromArgb(11, 18, 32);
    private static readonly Color Painel = Color.FromArgb(18, 28, 46);
    private static readonly Color PainelAlternado = Color.FromArgb(22, 34, 54);
    private static readonly Color Cabecalho = Color.FromArgb(27, 42, 65);
    private static readonly Color Texto = Color.FromArgb(229, 238, 249);
    private static readonly Color TextoSecundario = Color.FromArgb(145, 163, 184);
    private static readonly Color Borda = Color.FromArgb(47, 65, 91);
    private static readonly Color Destaque = Color.FromArgb(14, 165, 233);
    private static readonly Color Verde = Color.FromArgb(34, 197, 94);
    private static readonly Color Laranja = Color.FromArgb(245, 158, 11);

    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 35 };

    private readonly DataGridView _gradeRegistradores = new();
    private readonly DataGridView _gradeInstrucoes = new();
    private readonly DataGridView _gradeRam = new();
    private readonly DataGridView _gradeVram = new();
    private readonly DataGridView _gradeCache = new();
    private readonly DataGridView _gradeBenchmark = new();
    private readonly ListBox _listaEventos = new();
    private readonly RichTextBox _saidaAscii = new();
    private readonly Label _lblEstado = new();
    private readonly Label _lblPc = new();
    private readonly Label _lblInstrucoes = new();
    private readonly Label _lblCiclos = new();
    private readonly Label _lblCpi = new();
    private readonly Label _lblCache = new();
    private Label? _lblStatsCache;
    private readonly Label _lblBarramento = new();
    private readonly Label _lblPipelineResumo = new();
    private readonly Label[] _labelsPipelineDashboard = new Label[5];
    private readonly Label[] _labelsPipelineDetalhe = new Label[5];
    private readonly Label _lblBenchmarkInfo = new();
    private readonly Label _lblMemoriaInfo = new();
    private readonly Panel _diagramaArquitetura = new();
    private readonly ComboBox _seletorModo = new();
    private readonly Button _btnExecutar = new();
    private readonly Button _btnUmaEtapa = new();
    private readonly Button _btnPausar = new();
    private readonly Button _btnInterrupcao = new();
    private readonly Button _btnReiniciar = new();

    private AmbienteSimulador _ambiente = null!;
    private ModoExecucao _modo = ModoExecucao.CicloUnico;
    private uint[]? _benchmarkCarregado;
    private bool _inicializandoModo;

    public JanelaPrincipal()
    {
        Text = "RISC-V LAB";
        Width = 1580;
        Height = 980;
        MinimumSize = new Size(1180, 760);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Fundo;
        ForeColor = Texto;
        Font = new Font("Segoe UI", 9F, FontStyle.Regular);
        KeyPreview = true;

        ConstruirInterface();
        CriarAmbiente();
        AtualizarTudo();

        _timer.Tick += (_, _) => ExecutarPassoAutomatico();
        KeyDown += JanelaPrincipal_KeyDown;
        FormClosing += (_, _) => _timer.Stop();
    }

    private void ConstruirInterface()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Fundo,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(14),
            Margin = Padding.Empty
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(layout);

        layout.Controls.Add(CriarCabecalho(), 0, 0);
        layout.Controls.Add(CriarBarraFerramentas(), 0, 1);
        layout.Controls.Add(CriarCartoesMetricas(), 0, 2);
        layout.Controls.Add(CriarAreaPrincipal(), 0, 3);
    }

    private Control CriarCabecalho()
    {
        var painel = new Panel { Dock = DockStyle.Fill, BackColor = Fundo, Padding = new Padding(2, 2, 2, 7) };
        var titulo = new Label
        {
            Text = "RISC-V LAB",
            AutoSize = true,
            Font = new Font("Segoe UI", 19F, FontStyle.Bold),
            ForeColor = Texto,
            Location = new Point(4, 0)
        };
        var subtitulo = new Label
        {
            Text = "RV32I + BSWAP",
            AutoSize = true,
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            ForeColor = TextoSecundario,
            Location = new Point(7, 38)
        };
        var marca = new Label
        {
            Text = "UNISANTOS  /  ORGANIZAÇÃO DE COMPUTADORES",
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Font = new Font("Segoe UI", 8F, FontStyle.Bold),
            ForeColor = TextoSecundario
        };
        painel.Controls.Add(titulo);
        painel.Controls.Add(subtitulo);
        painel.Controls.Add(marca);
        painel.Resize += (_, _) => marca.Location = new Point(Math.Max(10, painel.Width - marca.Width - 8), 23);
        return painel;
    }

    private Control CriarBarraFerramentas()
    {
        var barra = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Painel,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(9, 8, 9, 7),
            Margin = new Padding(0, 0, 0, 5)
        };

        _btnExecutar.Text = "▶  Executar";
        EstilizarBotao(_btnExecutar, primario: true);
        _btnExecutar.Click += (_, _) => _timer.Start();

        _btnPausar.Text = "Ⅱ  Pausar";
        EstilizarBotao(_btnPausar);
        _btnPausar.Click += (_, _) => _timer.Stop();

        _btnUmaEtapa.Text = "▷  Uma instrução";
        EstilizarBotao(_btnUmaEtapa);
        _btnUmaEtapa.Click += (_, _) => ExecutarUmPasso();

        _btnInterrupcao.Text = "⚡  Interrupção (I)";
        EstilizarBotao(_btnInterrupcao, cor: Laranja);
        _btnInterrupcao.Click += (_, _) => DispararInterrupcao();

        _btnReiniciar.Text = "↻  Reiniciar";
        EstilizarBotao(_btnReiniciar);
        _btnReiniciar.Click += (_, _) => ReiniciarSimulador();

        var separador = new Label
        {
            Text = "│",
            AutoSize = true,
            ForeColor = Borda,
            Font = new Font("Segoe UI", 17F),
            Margin = new Padding(9, 0, 5, 0)
        };

        var lblModo = new Label
        {
            Text = "MICROARQUITETURA",
            AutoSize = true,
            ForeColor = TextoSecundario,
            Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
            Margin = new Padding(5, 10, 3, 0)
        };
        _seletorModo.DropDownStyle = ComboBoxStyle.DropDownList;
        _seletorModo.Width = 190;
        _seletorModo.Height = 31;
        _seletorModo.BackColor = Cabecalho;
        _seletorModo.ForeColor = Texto;
        _seletorModo.FlatStyle = FlatStyle.Flat;
        _seletorModo.Items.AddRange(["Ciclo único", "Pipeline (5 estágios)"]);
        _seletorModo.SelectedIndex = 0;
        _seletorModo.Margin = new Padding(4, 2, 4, 0);
        _seletorModo.SelectedIndexChanged += SeletorModo_SelectedIndexChanged;

        barra.Controls.AddRange([_btnExecutar, _btnPausar, _btnUmaEtapa, _btnInterrupcao, _btnReiniciar, separador, lblModo, _seletorModo]);
        return barra;
    }

    private Control CriarCartoesMetricas()
    {
        var faixa = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 6,
            RowCount = 1,
            BackColor = Fundo,
            Padding = new Padding(0, 3, 0, 7)
        };
        for (int coluna = 0; coluna < 6; coluna++)
            faixa.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 6f));

        faixa.Controls.Add(CriarCartao("PROGRAM COUNTER", _lblPc, "0x00000000"), 0, 0);
        faixa.Controls.Add(CriarCartao("INSTRUÇÕES", _lblInstrucoes, "0"), 1, 0);
        faixa.Controls.Add(CriarCartao("CICLOS DE CLOCK", _lblCiclos, "0"), 2, 0);
        faixa.Controls.Add(CriarCartao("CPI", _lblCpi, "0,000"), 3, 0);
        faixa.Controls.Add(CriarCartao("CACHE HIT RATE", _lblCache, "0,0%"), 4, 0);
        faixa.Controls.Add(CriarCartao("ESTADO DA CPU", _lblEstado, "Pausado"), 5, 0);
        return faixa;
    }

    private Control CriarCartao(string titulo, Label valor, string inicial)
    {
        var cartao = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Painel,
            Margin = new Padding(3, 0, 5, 0),
            Padding = new Padding(10, 7, 8, 5)
        };
        var lblTitulo = new Label
        {
            Text = titulo,
            Dock = DockStyle.Top,
            Height = 18,
            ForeColor = TextoSecundario,
            Font = new Font("Segoe UI", 7.2F, FontStyle.Bold)
        };
        valor.Text = inicial;
        valor.Dock = DockStyle.Fill;
        valor.ForeColor = Texto;
        valor.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
        valor.TextAlign = ContentAlignment.MiddleLeft;
        valor.AutoEllipsis = true;
        cartao.Controls.Add(valor);
        cartao.Controls.Add(lblTitulo);
        return cartao;
    }


    private Control CriarAreaPrincipal()
    {
        var divisao = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterWidth = 7,
            BackColor = Fundo,
            FixedPanel = FixedPanel.Panel1,
            Panel1MinSize = 0,
            Panel2MinSize = 0
        };

        divisao.Panel1.BackColor = Painel;
        divisao.Panel2.BackColor = Fundo;

        bool ajustandoDivisao = false;

        void AjustarDivisao()
        {
            if (ajustandoDivisao ||
                divisao.IsDisposed ||
                !divisao.IsHandleCreated)
                return;

            int larguraDisponivel =
                divisao.ClientSize.Width - divisao.SplitterWidth;

            if (larguraDisponivel <= 0)
                return;

            ajustandoDivisao = true;

            try
            {
                int minimoEsquerdo;
                int minimoDireito;

                if (larguraDisponivel >= 855)
                {
                    minimoEsquerdo = 255;
                    minimoDireito = 600;
                }
                else if (larguraDisponivel >= 500)
                {
                    minimoEsquerdo = Math.Min(
                        255, larguraDisponivel - 320);

                    minimoDireito = 320;
                }
                else
                {
                    minimoEsquerdo = 0;
                    minimoDireito = 0;
                }

                // Remove temporariamente as restrições anteriores.
                divisao.Panel1MinSize = 0;
                divisao.Panel2MinSize = 0;

                // Calcula uma divisão compatível com o espaço disponível.
                int distanciaMaxima =
                    larguraDisponivel - minimoDireito;

                int distanciaDesejada =
                    larguraDisponivel >= 500
                        ? 300
                        : (int)(larguraDisponivel * 0.35);

                int distancia = Math.Clamp(
                    distanciaDesejada,
                    minimoEsquerdo,
                    distanciaMaxima
                );

                divisao.SplitterDistance = distancia;

                // Aplica os limites somente depois do dimensionamento.
                divisao.Panel1MinSize = minimoEsquerdo;
                divisao.Panel2MinSize = minimoDireito;
            }
            finally
            {
                ajustandoDivisao = false;
            }
        }

        // Recalcula quando a janela muda de tamanho.
        divisao.Resize += (_, _) => AjustarDivisao();

        // Aguarda a criação da janela antes do primeiro ajuste.
        divisao.HandleCreated += (_, _) =>
        {
            if (!divisao.IsDisposed)
                divisao.BeginInvoke((Action)AjustarDivisao);
        };

        divisao.Panel1.Controls.Add(CriarPainelRegistradores());
        divisao.Panel2.Controls.Add(CriarAbasPrincipais());

        return divisao;
    }


    private Control CriarPainelRegistradores()
    {
        var painel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Painel,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(8)
        };
        painel.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));
        painel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var titulo = new Label
        {
            Text = "BANCO DE REGISTRADORES",
            Dock = DockStyle.Fill,
            ForeColor = Texto,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        };
        ConfigurarGrade(_gradeRegistradores);
        _gradeRegistradores.ReadOnly = true;
        _gradeRegistradores.Columns.Add(new DataGridViewTextBoxColumn { Name = "Reg", HeaderText = "REG", FillWeight = 42 });
        _gradeRegistradores.Columns.Add(new DataGridViewTextBoxColumn { Name = "Hex", HeaderText = "HEXADECIMAL", FillWeight = 100 });
        _gradeRegistradores.Columns.Add(new DataGridViewTextBoxColumn { Name = "Decimal", HeaderText = "DECIMAL", FillWeight = 80 });
        painel.Controls.Add(titulo, 0, 0);
        painel.Controls.Add(_gradeRegistradores, 0, 1);
        return painel;
    }

    private Control CriarAbasPrincipais()
    {
        var abas = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold)
        };
        EstilizarAbas(abas);
        abas.TabPages.Add(CriarPagina("Visão geral", CriarPainelVisaoGeral()));
        abas.TabPages.Add(CriarPagina("Instruções", CriarPainelInstrucoes()));
        abas.TabPages.Add(CriarPagina("Memória", CriarPainelMemoria()));
        abas.TabPages.Add(CriarPagina("Cache / MMU", CriarPainelCache()));
        abas.TabPages.Add(CriarPagina("Pipeline", CriarPainelPipeline()));
        abas.TabPages.Add(CriarPagina("Benchmark", CriarPainelBenchmark()));
        abas.TabPages.Add(CriarPagina("Eventos / E/S", CriarPainelEventos()));
        return abas;
    }

    private Control CriarPainelVisaoGeral()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(9),
            BackColor = Fundo
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 57));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 27));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 16));

        var painelDiagrama = CriarPainelComTitulo("ARQUITETURA DO COMPUTADOR", _diagramaArquitetura);
        _diagramaArquitetura.Dock = DockStyle.Fill;
        _diagramaArquitetura.BackColor = Painel;
        _diagramaArquitetura.Paint += DesenharDiagramaArquitetura;
        layout.Controls.Add(painelDiagrama, 0, 0);

        var painelPipeline = new Panel { Dock = DockStyle.Fill, BackColor = Painel, Padding = new Padding(10) };
        var tituloPipeline = new Label
        {
            Text = "FLUXO DE EXECUÇÃO",
            Dock = DockStyle.Top,
            Height = 22,
            ForeColor = TextoSecundario,
            Font = new Font("Segoe UI", 8F, FontStyle.Bold)
        };
        var faixaEstagios = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1, Padding = new Padding(0, 5, 0, 0) };
        for (int i = 0; i < 5; i++)
        {
            faixaEstagios.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            _labelsPipelineDashboard[i] = new Label
            {
                Dock = DockStyle.Fill,
                BackColor = Cabecalho,
                ForeColor = Texto,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                Margin = new Padding(3),
                Padding = new Padding(5),
                Text = i == 4 ? "PRÓXIMO PC" : $"ESTÁGIO {i + 1}"
            };
            faixaEstagios.Controls.Add(_labelsPipelineDashboard[i], i, 0);
        }
        painelPipeline.Controls.Add(faixaEstagios);
        painelPipeline.Controls.Add(tituloPipeline);
        layout.Controls.Add(painelPipeline, 0, 1);

        var rodape = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Painel,
            Padding = new Padding(12, 5, 12, 4),
            ColumnCount = 1,
            RowCount = 2
        };
        rodape.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        rodape.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        _lblMemoriaInfo.Dock = DockStyle.Fill;
        _lblMemoriaInfo.ForeColor = TextoSecundario;
        _lblMemoriaInfo.Font = new Font("Segoe UI", 8F, FontStyle.Regular);
        _lblMemoriaInfo.Text = "RAM 0x00000–0x7FFFF   ·   VRAM 0x80000–0x8FFFF   ·   Reservada 0x90000–0x9FBFF   ·   Periféricos 0x9FC00–0x9FFFF";
        _lblMemoriaInfo.TextAlign = ContentAlignment.MiddleLeft;
        _lblBarramento.Dock = DockStyle.Fill;
        _lblBarramento.ForeColor = TextoSecundario;
        _lblBarramento.Font = new Font("Consolas", 7.5F);
        _lblBarramento.TextAlign = ContentAlignment.MiddleLeft;
        rodape.Controls.Add(_lblMemoriaInfo, 0, 0);
        rodape.Controls.Add(_lblBarramento, 0, 1);
        layout.Controls.Add(rodape, 0, 2);
        return layout;
    }

    private Control CriarPainelInstrucoes()
    {
        var painel = new Panel { Dock = DockStyle.Fill, BackColor = Fundo, Padding = new Padding(9) };
        var titulo = new Label
        {
            Text = "MEMÓRIA DE INSTRUÇÕES  ·  CÓDIGO DE MÁQUINA DE 32 BITS",
            Dock = DockStyle.Top,
            Height = 30,
            ForeColor = TextoSecundario,
            Font = new Font("Segoe UI", 8F, FontStyle.Bold)
        };
        ConfigurarGrade(_gradeInstrucoes);
        _gradeInstrucoes.Columns.Add(new DataGridViewTextBoxColumn { Name = "Endereco", HeaderText = "ENDEREÇO", ReadOnly = true, FillWeight = 70 });
        _gradeInstrucoes.Columns.Add(new DataGridViewTextBoxColumn { Name = "Instrucao", HeaderText = "INSTRUÇÃO HEXADECIMAL · EDITÁVEL", FillWeight = 115 });
        _gradeInstrucoes.Columns.Add(new DataGridViewTextBoxColumn { Name = "Formato", HeaderText = "FORMATO", ReadOnly = true, FillWeight = 50 });
        _gradeInstrucoes.Columns.Add(new DataGridViewTextBoxColumn { Name = "Operacao", HeaderText = "OPERAÇÃO", ReadOnly = true, FillWeight = 70 });
        _gradeInstrucoes.CellEndEdit += GradeInstrucoes_CellEndEdit;
        painel.Controls.Add(_gradeInstrucoes);
        painel.Controls.Add(titulo);
        return painel;
    }

    private Control CriarPainelMemoria()
    {
        var abas = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
        EstilizarAbas(abas);
        abas.TabPages.Add(CriarPagina("RAM principal", CriarGradeMemoria(_gradeRam, "PALAVRA 32 BITS · EDITÁVEL")));
        abas.TabPages.Add(CriarPagina("VRAM", CriarGradeMemoria(_gradeVram, "PALAVRA 32 BITS · EDITÁVEL")));
        return abas;
    }

    private Control CriarGradeMemoria(DataGridView grade, string cabecalhoValor)
    {
        var painel = new Panel { Dock = DockStyle.Fill, BackColor = Fundo, Padding = new Padding(9) };
        ConfigurarGrade(grade);
        grade.Columns.Add(new DataGridViewTextBoxColumn { Name = "Endereco", HeaderText = "ENDEREÇO", ReadOnly = true, FillWeight = 75 });
        grade.Columns.Add(new DataGridViewTextBoxColumn { Name = "Valor", HeaderText = cabecalhoValor, FillWeight = 120 });
        grade.CellEndEdit += GradeMemoria_CellEndEdit;
        painel.Controls.Add(grade);
        return painel;
    }

    private Control CriarPainelCache()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(9), BackColor = Fundo };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var info = new Panel { Dock = DockStyle.Fill, BackColor = Painel, Padding = new Padding(12, 7, 12, 5) };
        var lblStatsCache = new Label
        {
            Text = "Cache ainda não acessada",
            Dock = DockStyle.Top,
            Height = 25,
            ForeColor = Texto,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold)
        };
        var detalhes = new Label
        {
            Text = "256 linhas · 64 conjuntos · 4 vias · 4 palavras por bloco · associativa por conjunto · LRU · write-through + write-allocate · MMIO sem cache",
            Dock = DockStyle.Bottom,
            Height = 22,
            ForeColor = TextoSecundario,
            Font = new Font("Segoe UI", 8F)
        };
        _lblStatsCache = lblStatsCache;
        info.Controls.Add(detalhes);
        info.Controls.Add(lblStatsCache);
        layout.Controls.Add(info, 0, 0);

        ConfigurarGrade(_gradeCache);
        _gradeCache.ReadOnly = true;
        _gradeCache.Columns.Add(new DataGridViewTextBoxColumn { Name = "Conjunto", HeaderText = "CONJUNTO", FillWeight = 48 });
        _gradeCache.Columns.Add(new DataGridViewTextBoxColumn { Name = "Via", HeaderText = "VIA", FillWeight = 30 });
        _gradeCache.Columns.Add(new DataGridViewTextBoxColumn { Name = "Valida", HeaderText = "VÁLIDA", FillWeight = 40 });
        _gradeCache.Columns.Add(new DataGridViewTextBoxColumn { Name = "Tag", HeaderText = "TAG", FillWeight = 65 });
        _gradeCache.Columns.Add(new DataGridViewTextBoxColumn { Name = "Base", HeaderText = "BLOCO BASE", FillWeight = 75 });
        _gradeCache.Columns.Add(new DataGridViewTextBoxColumn { Name = "Dados", HeaderText = "PALAVRAS DO BLOCO (4 × 32 BITS)", FillWeight = 190 });
        _gradeCache.Columns.Add(new DataGridViewTextBoxColumn { Name = "Uso", HeaderText = "LRU / ÚLTIMO USO", FillWeight = 60 });
        layout.Controls.Add(_gradeCache, 0, 1);
        return layout;
    }

    private Control CriarPainelPipeline()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(10), BackColor = Fundo };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 145));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _lblPipelineResumo.Dock = DockStyle.Fill;
        _lblPipelineResumo.BackColor = Painel;
        _lblPipelineResumo.ForeColor = Texto;
        _lblPipelineResumo.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _lblPipelineResumo.TextAlign = ContentAlignment.MiddleLeft;
        _lblPipelineResumo.Padding = new Padding(12);
        layout.Controls.Add(_lblPipelineResumo, 0, 0);

        var estagios = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1, Padding = new Padding(0, 9, 0, 9) };
        string[] nomes = ["IF · BUSCA", "ID · DECODIFICAÇÃO", "EX · EXECUÇÃO", "MEM · MEMÓRIA", "WB · ESCRITA"];
        for (int indice = 0; indice < 5; indice++)
        {
            estagios.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            var card = new Panel { Dock = DockStyle.Fill, BackColor = Painel, Margin = new Padding(4), Padding = new Padding(8) };
            var titulo = new Label { Text = nomes[indice], Dock = DockStyle.Top, Height = 28, ForeColor = Destaque, Font = new Font("Segoe UI", 8F, FontStyle.Bold) };
            _labelsPipelineDetalhe[indice] = new Label { Dock = DockStyle.Fill, ForeColor = Texto, Font = new Font("Consolas", 8F), TextAlign = ContentAlignment.MiddleLeft, Text = "Bolha" };
            card.Controls.Add(_labelsPipelineDetalhe[indice]);
            card.Controls.Add(titulo);
            estagios.Controls.Add(card, indice, 0);
        }
        layout.Controls.Add(estagios, 0, 1);

        var explicacao = new Label
        {
            Dock = DockStyle.Fill,
            BackColor = Painel,
            ForeColor = TextoSecundario,
            Padding = new Padding(14),
            Font = new Font("Segoe UI", 9F),
            Text = "O pipeline divide a execução em cinco estágios. O simulador implementa encaminhamento de resultados (forwarding), bolha para dependência load-use e descarte de instruções do caminho sequencial quando um branch ou jump é tomado. Os contadores abaixo permitem observar ciclos, CPI, bolhas e instruções descartadas."
        };
        layout.Controls.Add(explicacao, 0, 2);
        return layout;
    }

    private Control CriarPainelBenchmark()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(9), BackColor = Fundo };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 65));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 35));

        var barra = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Painel, Padding = new Padding(8), WrapContents = true };
        var btnDidatico = CriarBotao("▶  Benchmark didático", (_, _) => ExecutarBenchmark(ProgramaBenchmark.Criar()), primario: true);
        var btnCarregar = CriarBotao("＋  Carregar arquivo .hex", (_, _) => CarregarBenchmarkArquivo());
        var btnExecutarArquivo = CriarBotao("▷  Executar benchmark carregado", (_, _) =>
        {
            if (_benchmarkCarregado is null)
                MessageBox.Show(this, "Carregue primeiro um arquivo hexadecimal do benchmark.", "Benchmark", MessageBoxButtons.OK, MessageBoxIcon.Information);
            else
                ExecutarBenchmark(_benchmarkCarregado);
        });
        barra.Controls.AddRange([btnDidatico, btnCarregar, btnExecutarArquivo]);
        layout.Controls.Add(barra, 0, 0);

        ConfigurarGrade(_gradeBenchmark);
        _gradeBenchmark.ReadOnly = true;
        _gradeBenchmark.Columns.Add(new DataGridViewTextBoxColumn { Name = "Modo", HeaderText = "MICROARQUITETURA", FillWeight = 100 });
        _gradeBenchmark.Columns.Add(new DataGridViewTextBoxColumn { Name = "Instrucoes", HeaderText = "INSTRUÇÕES", FillWeight = 60 });
        _gradeBenchmark.Columns.Add(new DataGridViewTextBoxColumn { Name = "Ciclos", HeaderText = "CICLOS", FillWeight = 60 });
        _gradeBenchmark.Columns.Add(new DataGridViewTextBoxColumn { Name = "Cpi", HeaderText = "CPI", FillWeight = 45 });
        _gradeBenchmark.Columns.Add(new DataGridViewTextBoxColumn { Name = "Hits", HeaderText = "CACHE HITS", FillWeight = 60 });
        _gradeBenchmark.Columns.Add(new DataGridViewTextBoxColumn { Name = "Misses", HeaderText = "CACHE MISSES", FillWeight = 70 });
        _gradeBenchmark.Columns.Add(new DataGridViewTextBoxColumn { Name = "Substituicoes", HeaderText = "SUBSTITUIÇÕES", FillWeight = 75 });
        _gradeBenchmark.Columns.Add(new DataGridViewTextBoxColumn { Name = "Bolhas", HeaderText = "BOLHAS", FillWeight = 50 });
        _gradeBenchmark.Columns.Add(new DataGridViewTextBoxColumn { Name = "Forwarding", HeaderText = "FWD", FillWeight = 50 });
        _gradeBenchmark.Columns.Add(new DataGridViewTextBoxColumn { Name = "Desvios", HeaderText = "DESVIOS", FillWeight = 50 });
        _gradeBenchmark.Columns.Add(new DataGridViewTextBoxColumn { Name = "Descartadas", HeaderText = "DESCARTADAS", FillWeight = 70 });
        _gradeBenchmark.Columns.Add(new DataGridViewTextBoxColumn { Name = "HitRate", HeaderText = "HIT RATE", FillWeight = 65 });
        _gradeBenchmark.Columns.Add(new DataGridViewTextBoxColumn { Name = "Clock", HeaderText = "CLOCK (ps)", FillWeight = 65 });
        _gradeBenchmark.Columns.Add(new DataGridViewTextBoxColumn { Name = "Tempo", HeaderText = "TEMPO ARQUITETURAL (ns)", FillWeight = 100 });
        _gradeBenchmark.Columns.Add(new DataGridViewTextBoxColumn { Name = "TempoSoftware", HeaderText = "SIMULAÇÃO (ms)", FillWeight = 85 });
        layout.Controls.Add(_gradeBenchmark, 0, 1);

        _lblBenchmarkInfo.Dock = DockStyle.Fill;
        _lblBenchmarkInfo.BackColor = Painel;
        _lblBenchmarkInfo.ForeColor = TextoSecundario;
        _lblBenchmarkInfo.Padding = new Padding(12);
        _lblBenchmarkInfo.Font = new Font("Segoe UI", 8.5F);
        _lblBenchmarkInfo.Text = "O benchmark didático usa a mesma sequência para ciclo único e pipeline, incluindo operações aritméticas, acessos à RAM e dependências load-use. O tempo arquitetural é calculado por ciclos × período de clock estimado. O tempo de simulação do software é exibido separadamente. Para a pontuação oficial de performance, carregue o benchmark disponibilizado pelo professor.";
        layout.Controls.Add(_lblBenchmarkInfo, 0, 2);
        return layout;
    }

    private Control CriarPainelEventos()
    {
        var divisao = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterWidth = 6, BackColor = Fundo };
        divisao.Panel1.Padding = new Padding(8);
        divisao.Panel2.Padding = new Padding(8);

        var tituloEventos = new Label { Text = "HISTÓRICO DE EXECUÇÃO E BARRAMENTO", Dock = DockStyle.Top, Height = 25, ForeColor = TextoSecundario, Font = new Font("Segoe UI", 8F, FontStyle.Bold) };
        _listaEventos.Dock = DockStyle.Fill;
        _listaEventos.BackColor = Painel;
        _listaEventos.ForeColor = Texto;
        _listaEventos.BorderStyle = BorderStyle.None;
        _listaEventos.Font = new Font("Consolas", 9F);
        divisao.Panel1.Controls.Add(_listaEventos);
        divisao.Panel1.Controls.Add(tituloEventos);

        var tituloSaida = new Label { Text = "SAÍDA ASCII DA VRAM · E/S PROGRAMADA", Dock = DockStyle.Top, Height = 25, ForeColor = TextoSecundario, Font = new Font("Segoe UI", 8F, FontStyle.Bold) };
        _saidaAscii.Dock = DockStyle.Fill;
        _saidaAscii.BackColor = Painel;
        _saidaAscii.ForeColor = Verde;
        _saidaAscii.BorderStyle = BorderStyle.None;
        _saidaAscii.ReadOnly = true;
        _saidaAscii.Font = new Font("Consolas", 10F);
        _saidaAscii.WordWrap = false;
        divisao.Panel2.Controls.Add(_saidaAscii);
        divisao.Panel2.Controls.Add(tituloSaida);
        return divisao;
    }

    private Control CriarPainelComTitulo(string titulo, Control conteudo)
    {
        var painel = new Panel { Dock = DockStyle.Fill, BackColor = Painel, Padding = new Padding(10) };
        var lbl = new Label { Text = titulo, Dock = DockStyle.Top, Height = 23, ForeColor = TextoSecundario, Font = new Font("Segoe UI", 8F, FontStyle.Bold) };
        conteudo.Dock = DockStyle.Fill;
        painel.Controls.Add(conteudo);
        painel.Controls.Add(lbl);
        return painel;
    }


    private static void EstilizarAbas(TabControl abas)
    {
        abas.DrawMode = TabDrawMode.OwnerDrawFixed;
        abas.SizeMode = TabSizeMode.Fixed;
        abas.ItemSize = new Size(122, 31);
        abas.DrawItem += (_, e) =>
        {
            bool selecionada = e.Index == abas.SelectedIndex;
            Color fundo = selecionada ? Color.FromArgb(21, 73, 103) : Painel;
            Color texto = selecionada ? Color.White : TextoSecundario;
            using var pincelFundo = new SolidBrush(fundo);
            using var pincelTexto = new SolidBrush(texto);
            using var fonte = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            e.Graphics.FillRectangle(pincelFundo, e.Bounds);
            if (selecionada)
            {
                using var caneta = new Pen(Destaque, 2F);
                e.Graphics.DrawLine(caneta, e.Bounds.Left + 7, e.Bounds.Bottom - 2, e.Bounds.Right - 7, e.Bounds.Bottom - 2);
            }
            string titulo = abas.TabPages[e.Index].Text;
            TextRenderer.DrawText(e.Graphics, titulo, fonte, e.Bounds, texto,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        };
    }

    private static TabPage CriarPagina(string titulo, Control conteudo)
    {
        var pagina = new TabPage(titulo) { BackColor = Fundo, ForeColor = Texto, Padding = new Padding(2) };
        conteudo.Dock = DockStyle.Fill;
        pagina.Controls.Add(conteudo);
        return pagina;
    }

    private static void ConfigurarGrade(DataGridView grade)
    {
        grade.Dock = DockStyle.Fill;
        grade.AllowUserToAddRows = false;
        grade.AllowUserToDeleteRows = false;
        grade.AllowUserToResizeRows = false;
        grade.RowHeadersVisible = false;
        grade.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grade.MultiSelect = false;
        grade.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grade.BackgroundColor = Painel;
        grade.BorderStyle = BorderStyle.None;
        grade.GridColor = Borda;
        grade.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grade.EnableHeadersVisualStyles = false;
        grade.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        grade.ColumnHeadersHeight = 31;
        grade.ColumnHeadersDefaultCellStyle.BackColor = Cabecalho;
        grade.ColumnHeadersDefaultCellStyle.ForeColor = TextoSecundario;
        grade.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 7.5F, FontStyle.Bold);
        grade.DefaultCellStyle.BackColor = Painel;
        grade.DefaultCellStyle.ForeColor = Texto;
        grade.DefaultCellStyle.SelectionBackColor = Color.FromArgb(19, 91, 130);
        grade.DefaultCellStyle.SelectionForeColor = Color.White;
        grade.DefaultCellStyle.Font = new Font("Consolas", 8.5F);
        grade.AlternatingRowsDefaultCellStyle.BackColor = PainelAlternado;
        grade.RowTemplate.Height = 25;
    }

    private static void EstilizarBotao(Button botao, bool primario = false, Color? cor = null)
    {
        Color corBase = cor ?? (primario ? Destaque : Cabecalho);
        botao.AutoSize = true;
        botao.Height = 35;
        botao.Margin = new Padding(3, 0, 5, 0);
        botao.Padding = new Padding(9, 2, 9, 2);
        botao.FlatStyle = FlatStyle.Flat;
        botao.FlatAppearance.BorderSize = 1;
        botao.FlatAppearance.BorderColor = corBase;
        botao.BackColor = primario ? corBase : PainelAlternado;
        botao.ForeColor = Texto;
        botao.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        botao.Cursor = Cursors.Hand;
    }

    private static Button CriarBotao(string texto, EventHandler acao, bool primario = false)
    {
        var botao = new Button { Text = texto };
        EstilizarBotao(botao, primario);
        botao.Click += acao;
        return botao;
    }

    private void DesenharDiagramaArquitetura(object? sender, PaintEventArgs e)
    {
        Graphics grafico = e.Graphics;
        grafico.SmoothingMode = SmoothingMode.AntiAlias;
        int largura = _diagramaArquitetura.ClientSize.Width;
        int altura = _diagramaArquitetura.ClientSize.Height;
        if (largura < 400 || altura < 150)
            return;

        int y = Math.Max(35, altura / 3 - 5);
        int blocoLargura = Math.Min(170, (largura - 100) / 4);
        int blocoAltura = 62;
        int espacamento = Math.Max(15, (largura - (blocoLargura * 4) - 40) / 3);
        int x = 20;

        Rectangle cpu = new(x, y, blocoLargura, blocoAltura);
        Rectangle cache = new(x + blocoLargura + espacamento, y, blocoLargura, blocoAltura);
        Rectangle barramento = new(x + (blocoLargura + espacamento) * 2, y, blocoLargura, blocoAltura);
        Rectangle memoria = new(x + (blocoLargura + espacamento) * 3, y, blocoLargura, blocoAltura);

        DesenharBloco(grafico, cpu, "CPU RISC-V", "RV32I · BSWAP", Destaque);
        DesenharBloco(grafico, cache, "CACHE + MMU", "256 linhas · LRU", Color.FromArgb(8, 145, 178));
        DesenharBloco(grafico, barramento, "BARRAMENTO", "Endereço / Dados / Controle", Color.FromArgb(99, 102, 241));
        DesenharBloco(grafico, memoria, "MEMÓRIA", "RAM · VRAM · E/S", Color.FromArgb(22, 163, 74));

        using var caneta = new Pen(TextoSecundario, 2.2F) { EndCap = LineCap.ArrowAnchor };
        int meioY = y + blocoAltura / 2;
        grafico.DrawLine(caneta, cpu.Right + 4, meioY, cache.Left - 5, meioY);
        grafico.DrawLine(caneta, cache.Right + 4, meioY, barramento.Left - 5, meioY);
        grafico.DrawLine(caneta, barramento.Right + 4, meioY, memoria.Left - 5, meioY);

        int centroX = memoria.Left + memoria.Width / 2;
        int yInferior = Math.Min(altura - 34, y + blocoAltura + 46);
        grafico.DrawLine(caneta, centroX, memoria.Bottom + 2, centroX, yInferior - 7);
        using var fonte = new Font("Segoe UI", 8F, FontStyle.Bold);
        using var pincel = new SolidBrush(TextoSecundario);
        string rodape = "RAM PRINCIPAL  ·  VRAM  ·  PERIFÉRICOS MAPEADOS";
        SizeF tamanho = grafico.MeasureString(rodape, fonte);
        grafico.DrawString(rodape, fonte, pincel, Math.Max(8, centroX - tamanho.Width / 2), yInferior - 4);
    }

    private static void DesenharBloco(Graphics grafico, Rectangle retangulo, string titulo, string subtitulo, Color cor)
    {
        using var pincelFundo = new SolidBrush(PainelAlternado);
        using var pincelFaixa = new SolidBrush(cor);
        using var caneta = new Pen(Borda, 1.2F);
        using var fonteTitulo = new Font("Segoe UI", 9F, FontStyle.Bold);
        using var fonteSubtitulo = new Font("Segoe UI", 7F, FontStyle.Regular);
        using var pincelTexto = new SolidBrush(Texto);
        using var pincelSecundario = new SolidBrush(TextoSecundario);
        grafico.FillRectangle(pincelFundo, retangulo);
        grafico.DrawRectangle(caneta, retangulo);
        grafico.FillRectangle(pincelFaixa, retangulo.X, retangulo.Y, 5, retangulo.Height);
        grafico.DrawString(titulo, fonteTitulo, pincelTexto, retangulo.X + 13, retangulo.Y + 12);
        grafico.DrawString(subtitulo, fonteSubtitulo, pincelSecundario, retangulo.X + 13, retangulo.Y + 34);
    }

    private void CriarAmbiente()
    {
        _ambiente = FabricaSimulador.Criar(RegistrarMensagem, _modo);
    }

    private void SeletorModo_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_inicializandoModo)
            return;

        ModoExecucao novoModo = _seletorModo.SelectedIndex == 1
            ? ModoExecucao.Pipeline
            : ModoExecucao.CicloUnico;

        if (novoModo == _modo)
            return;

        _modo = novoModo;
        ReiniciarSimulador();
    }

    private void ReiniciarSimulador()
    {
        _timer.Stop();
        _listaEventos.Items.Clear();
        _saidaAscii.Clear();
        CriarAmbiente();
        RegistrarMensagem("Simulador reiniciado. Programa de demonstração, rotina de interrupção e cache recarregados.");
        AtualizarTudo();
    }

    private void ExecutarUmPasso()
    {
        try
        {
            bool houveAcao = _ambiente.CPU.ExecutarProximaInstrucao();
            if (!houveAcao)
                _timer.Stop();
            AtualizarTudo();
        }
        catch (Exception erro)
        {
            _timer.Stop();
            RegistrarMensagem("ERRO: " + erro.Message);
            MessageBox.Show(this, erro.Message, "Erro durante a execução", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ExecutarPassoAutomatico()
    {
        try
        {
            if (!_ambiente.CPU.ExecutarProximaInstrucao())
                _timer.Stop();
            AtualizarTudo();
        }
        catch (Exception erro)
        {
            _timer.Stop();
            RegistrarMensagem("ERRO: " + erro.Message);
            MessageBox.Show(this, erro.Message, "Erro durante a execução", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void DispararInterrupcao()
    {
        _ambiente.Teclado.ProcessarCaractere('I');
        RegistrarMensagem("Tecla I recebida: IRQ externa solicitada ao controlador de interrupções.");
        _timer.Start();
        AtualizarTudo();
    }

    private void JanelaPrincipal_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.I)
            return;

        if (_gradeInstrucoes.IsCurrentCellInEditMode
            || _gradeRam.IsCurrentCellInEditMode
            || _gradeVram.IsCurrentCellInEditMode)
            return;

        DispararInterrupcao();
        e.Handled = true;
        e.SuppressKeyPress = true;
    }

    private void AtualizarTudo()
    {
        AtualizarRegistradores();
        AtualizarInstrucoes();
        AtualizarMemoria(_gradeRam, ProgramaDemonstracao.EnderecoDadosRam, 48);
        AtualizarMemoria(_gradeVram, ProgramaDemonstracao.EnderecoBaseVram, 32);
        AtualizarCache();
        AtualizarPipeline();
        AtualizarMetricas();
        _diagramaArquitetura.Invalidate();
    }

    private void AtualizarMetricas()
    {
        _lblPc.Text = $"0x{_ambiente.CPU.PcAtual:X8}";
        _lblInstrucoes.Text = _ambiente.CPU.InstrucoesExecutadas.ToString(CultureInfo.InvariantCulture);
        _lblCiclos.Text = _ambiente.CPU.CiclosExecutados.ToString(CultureInfo.InvariantCulture);
        _lblCpi.Text = _ambiente.CPU.Cpi.ToString("F3", CultureInfo.GetCultureInfo("pt-BR"));
        _lblCache.Text = _ambiente.Cache.TaxaAcerto.ToString("P1", CultureInfo.GetCultureInfo("pt-BR"));

        string situacao = _ambiente.CPU.EstaFinalizado
            ? "Finalizado"
            : _ambiente.CPU.EmInterrupcao
                ? "Atendendo IRQ"
                : _ambiente.CPU.InterrupcaoPendente
                    ? "IRQ pendente"
                    : _timer.Enabled ? "Em execução" : "Pausado";
        _lblEstado.Text = situacao;
        _lblEstado.ForeColor = _ambiente.CPU.EstaFinalizado ? Verde : _ambiente.CPU.InterrupcaoPendente || _ambiente.CPU.EmInterrupcao ? Laranja : Texto;
        _lblBarramento.Text = $"Barramento: {_ambiente.Barramento.UltimaOperacao}  ·  A={_ambiente.Barramento.TotalLeituras}  ·  E={_ambiente.Barramento.TotalEscritas}  ·  Endereço 0x{_ambiente.Barramento.Endereco:X8}  ·  Dados 0x{_ambiente.Barramento.Dados:X8}";
        _lblCache.Text = $"{_ambiente.Cache.TaxaAcerto:P1}";
        string resumoCache = $"{_ambiente.Cache.Acertos} hits · {_ambiente.Cache.Faltas} misses · {_ambiente.Cache.Substituicoes} substituições · {_ambiente.Cache.LinhasValidas}/256 linhas válidas";
        _lblCache.Tag = resumoCache;
        if (_lblStatsCache is not null)
            _lblStatsCache.Text = resumoCache;
        _btnUmaEtapa.Text = _ambiente.CPU.EhPipeline ? "▷  Um ciclo" : "▷  Uma instrução";
    }

    private void AtualizarRegistradores()
    {
        _gradeRegistradores.Rows.Clear();
        for (int indice = 0; indice < 32; indice++)
        {
            uint valor = _ambiente.CPU.LerRegistrador(indice);
            int linha = _gradeRegistradores.Rows.Add($"x{indice}", $"0x{valor:X8}", valor.ToString(CultureInfo.InvariantCulture));
            if (indice == 0)
                _gradeRegistradores.Rows[linha].DefaultCellStyle.ForeColor = TextoSecundario;
        }
    }

    private void AtualizarInstrucoes()
    {
        _gradeInstrucoes.Rows.Clear();
        uint[] rotina = ProgramaDemonstracao.CriarRotinaInterrupcao();
        int totalLinhas = _ambiente.Programa.Length + rotina.Length;
        var decodificador = new Decodificador();

        for (int indice = 0; indice < totalLinhas; indice++)
        {
            uint endereco = indice < _ambiente.Programa.Length
                ? (uint)(indice * 4)
                : unchecked(_ambiente.ControladorInterrupcoes.EnderecoRotina + (uint)((indice - _ambiente.Programa.Length) * 4));

            uint instrucao = _ambiente.Memoria.LerPalavra(endereco);
            uint opcode = instrucao & 0x7Fu;
            FormatoInstrucao formato = decodificador.IdentificarFormato(opcode);
            string operacao = ObterNomeOperacao(decodificador, instrucao, formato);
            int linha = _gradeInstrucoes.Rows.Add($"0x{endereco:X8}", $"0x{instrucao:X8}", formato.ToString(), operacao);

            if (endereco == _ambiente.CPU.UltimoEndereco && !_ambiente.CPU.EstaFinalizado)
                _gradeInstrucoes.Rows[linha].DefaultCellStyle.BackColor = Color.FromArgb(20, 67, 91);
            else if (indice >= _ambiente.Programa.Length)
                _gradeInstrucoes.Rows[linha].DefaultCellStyle.ForeColor = TextoSecundario;
        }
    }

    private static string ObterNomeOperacao(Decodificador decodificador, uint instrucao, FormatoInstrucao formato)
    {
        uint opcode = instrucao & 0x7Fu;
        uint funct3 = (instrucao >> 12) & 0x7u;
        uint funct7 = (instrucao >> 25) & 0x7Fu;
        Operacao operacao = formato switch
        {
            FormatoInstrucao.R => decodificador.IdentificarOperacao(opcode, funct3, funct7),
            FormatoInstrucao.I => decodificador.IdentificarOperacaoI(opcode, funct3, funct7),
            FormatoInstrucao.S => decodificador.IdentificarOperacaoS(opcode, funct3),
            FormatoInstrucao.B => decodificador.IdentificarOperacaoB(opcode, funct3),
            FormatoInstrucao.U => decodificador.IdentificarOperacaoU(opcode),
            FormatoInstrucao.J => decodificador.IdentificarOperacaoJ(opcode),
            FormatoInstrucao.Custom => decodificador.IdentificarOperacaoCustom(opcode),
            _ => Operacao.NaoReconhecida
        };
        return operacao == Operacao.NaoReconhecida ? "—" : operacao.ToString().ToUpperInvariant();
    }

    private void AtualizarMemoria(DataGridView grade, uint enderecoInicial, int quantidadePalavras)
    {
        grade.Rows.Clear();
        for (int indice = 0; indice < quantidadePalavras; indice++)
        {
            uint endereco = unchecked(enderecoInicial + (uint)(indice * 4));
            uint valor = _ambiente.Memoria.LerPalavra(endereco);
            grade.Rows.Add($"0x{endereco:X8}", $"0x{valor:X8}");
        }
    }

    private void AtualizarCache()
    {
        _gradeCache.Rows.Clear();
        foreach (LinhaCacheSnapshot linha in _ambiente.Cache.ObterSnapshot())
        {
            string dados = $"{linha.Palavra0:X8}  {linha.Palavra1:X8}  {linha.Palavra2:X8}  {linha.Palavra3:X8}";
            int indice = _gradeCache.Rows.Add(linha.Conjunto, linha.Via, linha.Valida ? "SIM" : "NÃO", $"0x{linha.Tag:X}", linha.Valida ? $"0x{linha.EnderecoBaseBloco:X8}" : "—", linha.Valida ? dados : "—", linha.Valida ? linha.UltimoUso.ToString(CultureInfo.InvariantCulture) : "—");
            if (!linha.Valida)
                _gradeCache.Rows[indice].DefaultCellStyle.ForeColor = TextoSecundario;
        }
        string resumoCache = $"{_ambiente.Cache.Acertos} hits · {_ambiente.Cache.Faltas} misses · {_ambiente.Cache.Substituicoes} substituições · {_ambiente.Cache.LinhasValidas}/256 linhas válidas";
        _lblCache.Tag = resumoCache;
        if (_lblStatsCache is not null)
            _lblStatsCache.Text = resumoCache;
    }

    private void AtualizarPipeline()
    {
        string[] estagios = _ambiente.CPU.EstagiosPipeline;
        for (int indice = 0; indice < _labelsPipelineDashboard.Length; indice++)
        {
            if (indice >= estagios.Length)
                continue;
            _labelsPipelineDashboard[indice].Text = estagios[indice];
            _labelsPipelineDashboard[indice].BackColor = _ambiente.CPU.EhPipeline ? Cabecalho : PainelAlternado;
            _labelsPipelineDetalhe[indice].Text = estagios[indice];
            _labelsPipelineDetalhe[indice].BackColor = _ambiente.CPU.EhPipeline ? Cabecalho : PainelAlternado;
        }

        if (_ambiente.ProcessadorPipeline is ProcessadorPipeline pipeline)
        {
            _lblPipelineResumo.Text = $"PIPELINE ATIVO  ·  5 ESTÁGIOS  ·  PRÓXIMO PC 0x{_ambiente.CPU.PcAtual:X8}  ·  CPI {_ambiente.CPU.Cpi:F3}  ·  BOLHAS LOAD-USE {pipeline.BolhasPorDependencia}  ·  FORWARDING {pipeline.Encaminhamentos}  ·  DESVIOS TOMADOS {pipeline.DesviosTomados}  ·  INSTRUÇÕES DESCARTADAS {pipeline.InstrucoesDescartadas}";
        }
        else
        {
            _lblPipelineResumo.Text = "MODO CICLO ÚNICO ATIVO  ·  Cada chamada executa uma instrução completa em um ciclo. Selecione Pipeline (5 estágios) na barra superior para comparar as microarquiteturas.";
        }
    }

    private void GradeInstrucoes_CellEndEdit(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != 1)
            return;

        if (_timer.Enabled)
        {
            MessageBox.Show(this, "Pause a CPU antes de editar as instruções.", "CPU em execução", MessageBoxButtons.OK, MessageBoxIcon.Information);
            AtualizarTudo();
            return;
        }

        try
        {
            uint endereco = LerHex(_gradeInstrucoes.Rows[e.RowIndex].Cells[0].Value?.ToString());
            uint valor = LerHex(_gradeInstrucoes.Rows[e.RowIndex].Cells[1].Value?.ToString());
            _ambiente.CPU.EscreverMemoria(endereco, valor);
            RegistrarMensagem($"Memória de instruções alterada em 0x{endereco:X8} para 0x{valor:X8}.");
            AtualizarTudo();
        }
        catch (Exception erro)
        {
            MessageBox.Show(this, erro.Message, "Valor inválido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            AtualizarTudo();
        }
    }

    private void GradeMemoria_CellEndEdit(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != 1 || sender is not DataGridView grade)
            return;

        if (_timer.Enabled)
        {
            MessageBox.Show(this, "Pause a CPU antes de editar a memória.", "CPU em execução", MessageBoxButtons.OK, MessageBoxIcon.Information);
            AtualizarTudo();
            return;
        }

        try
        {
            uint endereco = LerHex(grade.Rows[e.RowIndex].Cells[0].Value?.ToString());
            uint valor = LerHex(grade.Rows[e.RowIndex].Cells[1].Value?.ToString());
            _ambiente.CPU.EscreverMemoria(endereco, valor);
            RegistrarMensagem($"Memória alterada em 0x{endereco:X8} para 0x{valor:X8}.");
            AtualizarTudo();
        }
        catch (Exception erro)
        {
            MessageBox.Show(this, erro.Message, "Valor inválido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            AtualizarTudo();
        }
    }

    private void ExecutarBenchmark(uint[] programa)
    {
        _timer.Stop();
        Cursor = Cursors.WaitCursor;
        try
        {
            ComparacaoBenchmark comparacao = ExecutorBenchmark.Executar(programa);
            _gradeBenchmark.Rows.Clear();
            AdicionarLinhaBenchmark(comparacao.CicloUnico);
            AdicionarLinhaBenchmark(comparacao.Pipeline);

            _lblBenchmarkInfo.Text = $"Benchmark concluído com {programa.Length} palavras carregadas. Speedup arquitetural estimado: {comparacao.SpeedupArquitetural:F2}×. {comparacao.Observacao} Períodos modelados: ciclo único = {ExecutorBenchmark.PeriodoCicloUnicoPs:F0} ps; pipeline = {ExecutorBenchmark.PeriodoPipelinePs:F0} ps. Os atrasos são hipóteses didáticas configuráveis, não medições físicas nem valores fornecidos pelo professor.";
            RegistrarMensagem($"Benchmark concluído. Speedup arquitetural estimado: {comparacao.SpeedupArquitetural:F2}x.");
        }
        catch (Exception erro)
        {
            MessageBox.Show(this, erro.Message, "Falha no benchmark", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void AdicionarLinhaBenchmark(ResultadoBenchmark resultado)
    {
        _gradeBenchmark.Rows.Add(
            resultado.Microarquitetura,
            resultado.Instrucoes,
            resultado.Ciclos,
            resultado.Cpi.ToString("F3", CultureInfo.InvariantCulture),
            resultado.CacheAcertos,
            resultado.CacheFaltas,
            resultado.CacheSubstituicoes,
            resultado.BolhasLoadUse,
            resultado.Encaminhamentos,
            resultado.DesviosTomados,
            resultado.InstrucoesDescartadas,
            resultado.TaxaAcerto.ToString("P1", CultureInfo.InvariantCulture),
            resultado.PeriodoClockPs.ToString("F0", CultureInfo.InvariantCulture),
            resultado.TempoArquiteturalNs.ToString("F3", CultureInfo.InvariantCulture),
            resultado.TempoSimuladorMs.ToString("F3", CultureInfo.InvariantCulture));
    }

    private void CarregarBenchmarkArquivo()
    {
        using var dialogo = new OpenFileDialog
        {
            Title = "Carregar benchmark do professor",
            Filter = "Código hexadecimal (*.hex;*.txt;*.mem)|*.hex;*.txt;*.mem|Todos os arquivos (*.*)|*.*",
            CheckFileExists = true
        };

        if (dialogo.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            _benchmarkCarregado = ProgramaBenchmark.LerArquivoHexadecimal(dialogo.FileName);
            _lblBenchmarkInfo.Text = $"Arquivo carregado: {Path.GetFileName(dialogo.FileName)} · {_benchmarkCarregado.Length} instruções reconhecidas. Clique em 'Executar benchmark carregado' para comparar ciclo único e pipeline.";
            RegistrarMensagem($"Benchmark hexadecimal carregado: {_benchmarkCarregado.Length} palavras.");
        }
        catch (Exception erro)
        {
            MessageBox.Show(this, erro.Message, "Não foi possível carregar o benchmark", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static uint LerHex(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            throw new FormatException("Informe um valor hexadecimal.");

        string limpo = texto.Trim();
        if (limpo.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            limpo = limpo[2..];

        return uint.Parse(limpo, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
    }

    private void RegistrarMensagem(string mensagem)
    {
        if (IsDisposed)
            return;

        if (InvokeRequired)
        {
            BeginInvoke(new Action<string>(RegistrarMensagem), mensagem);
            return;
        }

        _listaEventos.Items.Add($"{DateTime.Now:HH:mm:ss}  {mensagem}");
        if (_listaEventos.Items.Count > 2000)
            _listaEventos.Items.RemoveAt(0);

        if (mensagem.StartsWith("[E/S programada", StringComparison.Ordinal)
            || mensagem.StartsWith("[E/S mapeada", StringComparison.Ordinal))
            _saidaAscii.AppendText(mensagem + Environment.NewLine);

        if (_listaEventos.Items.Count > 0)
            _listaEventos.TopIndex = _listaEventos.Items.Count - 1;
    }
}
