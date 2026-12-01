namespace SimuladorRiscV;

// Microarquitetura didática de cinco estágios: IF, ID, EX, MEM e WB.
// Implementa encaminhamento de resultados, bolha para dependência load-use e
// descarte de instruções especulativas quando um desvio é tomado.
internal sealed class ProcessadorPipeline : IProcessador
{
    private struct EstagioIFID
    {
        public bool Valido;
        public uint Pc;
        public uint Instrucao;
    }

    private struct EstagioIDEX
    {
        public bool Valido;
        public uint Pc;
        public uint Instrucao;
        public FormatoInstrucao Formato;
        public Operacao Operacao;
        public int Rd;
        public int Rs1;
        public int Rs2;
        public uint ValorRs1;
        public uint ValorRs2;
        public uint Imediato;
        public bool UsaRs1;
        public bool UsaRs2;
        public bool EscreveRegistrador;
        public bool LeMemoria;
        public bool EscreveMemoria;
        public string? NomeOperacao;
    }

    private struct EstagioEXMEM
    {
        public bool Valido;
        public uint Pc;
        public uint Instrucao;
        public FormatoInstrucao Formato;
        public int Rd;
        public bool EscreveRegistrador;
        public bool LeMemoria;
        public bool EscreveMemoria;
        public uint Resultado;
        public uint EnderecoMemoria;
        public uint DadosParaEscrita;
        public uint ProximoPc;
        public string? NomeOperacao;
        public bool RetornoInterrupcao;
    }

    private struct EstagioMEMWB
    {
        public bool Valido;
        public uint Pc;
        public uint Instrucao;
        public FormatoInstrucao Formato;
        public int Rd;
        public bool EscreveRegistrador;
        public uint ValorEscrita;
        public uint ProximoPc;
        public string? NomeOperacao;
        public bool RetornoInterrupcao;
    }

    private readonly BancoRegistradores _banco;
    private readonly ContadorPrograma _pc;
    private readonly MMU _mmu;
    private readonly Decodificador _decodificador;
    private readonly ULA _ula;
    private readonly ControladorInterrupcoes _interrupcoes;
    private readonly ModuloEntradaSaida _entradaSaida;
    private readonly uint _fimPrograma;
    private readonly uint _fimRotinaInterrupcao;

    private uint _pcBusca;
    private bool _drenandoParaInterrupcao;
    private bool _aguardandoConclusaoRetorno;
    private EstagioIFID _ifid;
    private EstagioIDEX _idex;
    private EstagioEXMEM _exmem;
    private EstagioMEMWB _memwb;

    public event Action<string>? Log;

    public int InstrucoesExecutadas { get; private set; }
    public int CiclosExecutados { get; private set; }
    public int BolhasPorDependencia { get; private set; }
    public int Encaminhamentos { get; private set; }
    public int DesviosTomados { get; private set; }
    public int InstrucoesDescartadas { get; private set; }
    public bool EhPipeline => true;
    public double Cpi => InstrucoesExecutadas == 0 ? 0 : (double)CiclosExecutados / InstrucoesExecutadas;
    public uint UltimoEndereco { get; private set; }
    public uint UltimaInstrucao { get; private set; }
    public string UltimaOperacao { get; private set; } = "Aguardando";
    public uint PcAtual => _pc.Ler();
    public bool EmInterrupcao => _interrupcoes.EmAtendimento;
    public bool InterrupcaoPendente => _interrupcoes.InterrupcaoPendente;

    public string[] EstagiosPipeline =>
    [
        _ifid.Valido ? $"IF/ID  ·  PC 0x{_ifid.Pc:X8}  ·  0x{_ifid.Instrucao:X8}" : "IF/ID  ·  Bolha",
        _idex.Valido ? $"ID/EX  ·  {_idex.NomeOperacao}  ·  PC 0x{_idex.Pc:X8}" : "ID/EX  ·  Bolha",
        _exmem.Valido ? $"EX/MEM  ·  {_exmem.NomeOperacao}  ·  PC 0x{_exmem.Pc:X8}" : "EX/MEM  ·  Bolha",
        _memwb.Valido ? $"MEM/WB  ·  {_memwb.NomeOperacao}  ·  PC 0x{_memwb.Pc:X8}" : "MEM/WB  ·  Bolha",
        InstrucoesExecutadas > 0 ? $"WB  ·  {UltimaOperacao}  ·  PC 0x{UltimoEndereco:X8}" : "WB  ·  Bolha"
    ];

    public bool EstaFinalizado =>
        _pcBusca >= _fimPrograma &&
        PipelineVazio() &&
        !_interrupcoes.EmAtendimento &&
        !_interrupcoes.InterrupcaoPendente &&
        !_drenandoParaInterrupcao &&
        !_aguardandoConclusaoRetorno;

    public ProcessadorPipeline(
        BancoRegistradores banco,
        ContadorPrograma pc,
        Decodificador decodificador,
        ULA ula,
        MMU mmu,
        ControladorInterrupcoes interrupcoes,
        ModuloEntradaSaida entradaSaida,
        uint fimPrograma,
        uint fimRotinaInterrupcao)
    {
        _banco = banco;
        _pc = pc;
        _pcBusca = pc.Ler();
        _decodificador = decodificador;
        _ula = ula;
        _mmu = mmu;
        _interrupcoes = interrupcoes;
        _entradaSaida = entradaSaida;
        _fimPrograma = fimPrograma;
        _fimRotinaInterrupcao = fimRotinaInterrupcao;
    }

    public uint LerRegistrador(int indice) => _banco.Ler(indice);
    public uint LerMemoria(uint endereco) => _mmu.LerPalavra(endereco);
    public void EscreverMemoria(uint endereco, uint valor) => _mmu.EscreverPalavra(endereco, valor);
    public void SolicitarInterrupcao() => _interrupcoes.SolicitarInterrupcao();

    // Cada chamada avança exatamente um ciclo de clock da microarquitetura pipeline.
    public bool ExecutarProximaInstrucao()
    {
        if (EstaFinalizado)
            return false;

        CiclosExecutados++;

        if (_interrupcoes.InterrupcaoPendente && !_interrupcoes.EmAtendimento)
            _drenandoParaInterrupcao = true;

        EstagioIFID ifidAnterior = _ifid;
        EstagioIDEX idexAnterior = _idex;
        EstagioEXMEM exmemAnterior = _exmem;
        EstagioMEMWB memwbAnterior = _memwb;

        // WB: escreve no banco o resultado que chegou ao último estágio.
        if (memwbAnterior.Valido)
            ExecutarEstagioWB(memwbAnterior);

        // ID: decodifica a instrução que estava no registrador IF/ID.
        EstagioIDEX instrucaoDecodificada = ifidAnterior.Valido
            ? Decodificar(ifidAnterior)
            : default;

        bool dependenciaLoadUse = idexAnterior.Valido
            && idexAnterior.LeMemoria
            && idexAnterior.Rd != 0
            && ifidAnterior.Valido
            && ((instrucaoDecodificada.UsaRs1 && instrucaoDecodificada.Rs1 == idexAnterior.Rd)
                || (instrucaoDecodificada.UsaRs2 && instrucaoDecodificada.Rs2 == idexAnterior.Rd));

        // IF: busca especulativamente a próxima instrução. Se EX tomar um desvio,
        // a instrução buscada e a que estava em ID serão descartadas.
        EstagioIFID instrucaoBuscada = default;
        bool podeBuscar = !dependenciaLoadUse
            && !_drenandoParaInterrupcao
            && !_aguardandoConclusaoRetorno
            && (_interrupcoes.EmAtendimento
                ? _pcBusca < _fimRotinaInterrupcao
                : _pcBusca < _fimPrograma);

        if (podeBuscar)
        {
            uint pcBuscado = _pcBusca;
            uint palavra = _mmu.LerPalavra(pcBuscado);
            instrucaoBuscada = new EstagioIFID
            {
                Valido = true,
                Pc = pcBuscado,
                Instrucao = palavra
            };
            _pcBusca = unchecked(_pcBusca + 4u);
            _pc.Definir(_pcBusca);
        }

        // MEM: acessa a memória para a instrução que estava em EX/MEM.
        EstagioMEMWB novoMEMWB = ExecutarEstagioMEM(exmemAnterior);

        // EX: calcula a operação usando encaminhamento (forwarding) quando necessário.
        bool redirecionarFluxo = false;
        uint destinoDesvio = 0;
        EstagioEXMEM novoEXMEM = idexAnterior.Valido
            ? ExecutarEstagioEX(
                idexAnterior,
                exmemAnterior,
                memwbAnterior,
                out redirecionarFluxo,
                out destinoDesvio)
            : default;

        if (redirecionarFluxo)
        {
            // Descarte das instruções mais jovens que seguiram pelo caminho sequencial.
            if (ifidAnterior.Valido)
                InstrucoesDescartadas++;
            if (instrucaoBuscada.Valido)
                InstrucoesDescartadas++;

            DesviosTomados++;
            _pcBusca = destinoDesvio;
            _pc.Definir(_pcBusca);
            _ifid = default;
            _idex = default;

            if (novoEXMEM.RetornoInterrupcao)
                _aguardandoConclusaoRetorno = true;
        }
        else if (dependenciaLoadUse)
        {
            // O dado de LW só estará disponível após MEM. Mantemos IF/ID e PC
            // parados por um ciclo e inserimos uma bolha em ID/EX.
            BolhasPorDependencia++;
            _ifid = ifidAnterior;
            _idex = default;
        }
        else
        {
            _idex = instrucaoDecodificada;
            _ifid = instrucaoBuscada;
        }

        _exmem = novoEXMEM;
        _memwb = novoMEMWB;

        // Interrupções são aceitas quando as instruções já iniciadas terminam.
        if (_drenandoParaInterrupcao && PipelineVazio()
            && _interrupcoes.TentarIniciar(_pcBusca, out uint pcRetorno))
        {
            _banco.Escrever(31, pcRetorno);
            _pcBusca = _interrupcoes.EnderecoRotina;
            _pc.Definir(_pcBusca);
            UltimaOperacao = "Entrada na rotina de interrupção";
            _drenandoParaInterrupcao = false;
            _aguardandoConclusaoRetorno = false;
            Registrar($"INTERRUPÇÃO: pipeline drenado; PC de retorno salvo em x31 = 0x{pcRetorno:X8}; vetor = 0x{_interrupcoes.EnderecoRotina:X8}.");
        }

        return true;
    }

    private void ExecutarEstagioWB(EstagioMEMWB instrucao)
    {
        if (instrucao.EscreveRegistrador)
            _banco.Escrever(instrucao.Rd, instrucao.ValorEscrita);

        InstrucoesExecutadas++;
        UltimoEndereco = instrucao.Pc;
        UltimaInstrucao = instrucao.Instrucao;
        UltimaOperacao = instrucao.NomeOperacao ?? "Instrução";

        _entradaSaida.VerificarSaidaProgramada(InstrucoesExecutadas);
        Registrar($"#{InstrucoesExecutadas:D4} | ciclo {CiclosExecutados:D5} | PC 0x{instrucao.Pc:X8} | 0x{instrucao.Instrucao:X8} | {instrucao.Formato} / {UltimaOperacao} | próximo PC 0x{instrucao.ProximoPc:X8}");

        if (instrucao.RetornoInterrupcao && _interrupcoes.ConcluirSeRetornou(instrucao.ProximoPc))
        {
            _aguardandoConclusaoRetorno = false;
            Registrar($"RETORNO DA INTERRUPÇÃO: execução retomada em 0x{instrucao.ProximoPc:X8}.");
        }
    }

    private EstagioMEMWB ExecutarEstagioMEM(EstagioEXMEM instrucao)
    {
        if (!instrucao.Valido)
            return default;

        uint valorEscrita = instrucao.Resultado;
        if (instrucao.LeMemoria)
            valorEscrita = _mmu.LerPalavra(instrucao.EnderecoMemoria);

        if (instrucao.EscreveMemoria)
            _mmu.EscreverPalavra(instrucao.EnderecoMemoria, instrucao.DadosParaEscrita);

        return new EstagioMEMWB
        {
            Valido = true,
            Pc = instrucao.Pc,
            Instrucao = instrucao.Instrucao,
            Formato = instrucao.Formato,
            Rd = instrucao.Rd,
            EscreveRegistrador = instrucao.EscreveRegistrador,
            ValorEscrita = valorEscrita,
            ProximoPc = instrucao.ProximoPc,
            NomeOperacao = instrucao.NomeOperacao,
            RetornoInterrupcao = instrucao.RetornoInterrupcao
        };
    }

    private EstagioEXMEM ExecutarEstagioEX(
        EstagioIDEX instrucao,
        EstagioEXMEM exmemAnterior,
        EstagioMEMWB memwbAnterior,
        out bool redirecionarFluxo,
        out uint destinoDesvio)
    {
        redirecionarFluxo = false;
        destinoDesvio = 0;

        if (instrucao.Formato == FormatoInstrucao.NaoReconhecido || instrucao.Operacao == Operacao.NaoReconhecida)
            throw new InvalidOperationException($"Instrução inválida no endereço 0x{instrucao.Pc:X8}.");

        uint valorRs1 = instrucao.UsaRs1
            ? ResolverEncaminhamento(instrucao.Rs1, instrucao.ValorRs1, exmemAnterior, memwbAnterior)
            : instrucao.ValorRs1;
        uint valorRs2 = instrucao.UsaRs2
            ? ResolverEncaminhamento(instrucao.Rs2, instrucao.ValorRs2, exmemAnterior, memwbAnterior)
            : instrucao.ValorRs2;
        uint proximoPc = unchecked(instrucao.Pc + 4u);

        var resultado = new EstagioEXMEM
        {
            Valido = true,
            Pc = instrucao.Pc,
            Instrucao = instrucao.Instrucao,
            Formato = instrucao.Formato,
            Rd = instrucao.Rd,
            EscreveRegistrador = instrucao.EscreveRegistrador,
            NomeOperacao = instrucao.NomeOperacao,
            ProximoPc = proximoPc
        };

        switch (instrucao.Formato)
        {
            case FormatoInstrucao.R:
                resultado.Resultado = _ula.Executar(instrucao.Operacao, valorRs1, valorRs2);
                break;

            case FormatoInstrucao.I:
                if (instrucao.Operacao == Operacao.Lw)
                {
                    resultado.LeMemoria = true;
                    resultado.EnderecoMemoria = unchecked(valorRs1 + instrucao.Imediato);
                }
                else if (instrucao.Operacao == Operacao.Jalr)
                {
                    uint alvo = unchecked(valorRs1 + instrucao.Imediato) & 0xFFFFFFFEu;
                    resultado.Resultado = proximoPc;
                    resultado.ProximoPc = alvo;
                    redirecionarFluxo = true;
                    destinoDesvio = alvo;
                    resultado.RetornoInterrupcao = _interrupcoes.EmAtendimento && alvo == _interrupcoes.PcRetorno;
                }
                else
                {
                    uint segundoOperando = instrucao.Operacao is Operacao.Slli or Operacao.Srli or Operacao.Srai
                        ? instrucao.Imediato & 0x1Fu
                        : instrucao.Imediato;
                    resultado.Resultado = _ula.Executar(instrucao.Operacao, valorRs1, segundoOperando);
                }
                break;

            case FormatoInstrucao.S:
                resultado.EscreveMemoria = true;
                resultado.EnderecoMemoria = unchecked(valorRs1 + instrucao.Imediato);
                resultado.DadosParaEscrita = valorRs2;
                break;

            case FormatoInstrucao.B:
                if (_ula.Executar(instrucao.Operacao, valorRs1, valorRs2) != 0)
                {
                    uint alvo = unchecked(instrucao.Pc + instrucao.Imediato);
                    resultado.ProximoPc = alvo;
                    redirecionarFluxo = true;
                    destinoDesvio = alvo;
                }
                break;

            case FormatoInstrucao.U:
                resultado.Resultado = instrucao.Operacao == Operacao.Lui
                    ? instrucao.Imediato
                    : unchecked(instrucao.Pc + instrucao.Imediato);
                break;

            case FormatoInstrucao.J:
                uint destinoJal = unchecked(instrucao.Pc + instrucao.Imediato);
                resultado.Resultado = proximoPc;
                resultado.ProximoPc = destinoJal;
                redirecionarFluxo = true;
                destinoDesvio = destinoJal;
                break;

            case FormatoInstrucao.Custom:
                resultado.Resultado = _ula.Executar(instrucao.Operacao, valorRs1, 0);
                break;

            default:
                throw new InvalidOperationException("Formato de instrução não suportado pelo pipeline.");
        }

        return resultado;
    }

    private uint ResolverEncaminhamento(
        int registrador,
        uint valorOriginal,
        EstagioEXMEM exmemAnterior,
        EstagioMEMWB memwbAnterior)
    {
        if (registrador == 0)
            return 0;

        // Resultado de ALU pode ser encaminhado de EX/MEM. LW ainda não tem dado aqui.
        if (exmemAnterior.Valido
            && exmemAnterior.EscreveRegistrador
            && !exmemAnterior.LeMemoria
            && exmemAnterior.Rd == registrador)
        {
            Encaminhamentos++;
            return exmemAnterior.Resultado;
        }

        if (memwbAnterior.Valido
            && memwbAnterior.EscreveRegistrador
            && memwbAnterior.Rd == registrador)
        {
            Encaminhamentos++;
            return memwbAnterior.ValorEscrita;
        }

        return valorOriginal;
    }

    private EstagioIDEX Decodificar(EstagioIFID instrucao)
    {
        uint palavra = instrucao.Instrucao;
        uint opcode = palavra & 0x7Fu;
        uint rd = (palavra >> 7) & 0x1Fu;
        uint funct3 = (palavra >> 12) & 0x7u;
        uint rs1 = (palavra >> 15) & 0x1Fu;
        uint rs2 = (palavra >> 20) & 0x1Fu;
        uint campoSuperior = (palavra >> 25) & 0x7Fu;
        FormatoInstrucao formato = _decodificador.IdentificarFormato(opcode);
        Operacao operacao;
        uint imediato = 0;
        bool usaRs1 = false;
        bool usaRs2 = false;
        bool escreveRegistrador = false;
        bool leMemoria = false;
        bool escreveMemoria = false;

        switch (formato)
        {
            case FormatoInstrucao.R:
                operacao = _decodificador.IdentificarOperacao(opcode, funct3, campoSuperior);
                usaRs1 = true;
                usaRs2 = true;
                escreveRegistrador = true;
                break;

            case FormatoInstrucao.I:
                operacao = _decodificador.IdentificarOperacaoI(opcode, funct3, campoSuperior);
                imediato = EstenderSinal((palavra >> 20) & 0xFFFu, 12);
                usaRs1 = true;
                escreveRegistrador = true;
                leMemoria = operacao == Operacao.Lw;
                break;

            case FormatoInstrucao.S:
                operacao = _decodificador.IdentificarOperacaoS(opcode, funct3);
                uint imediatoS = ((palavra >> 25) & 0x7Fu) << 5 | ((palavra >> 7) & 0x1Fu);
                imediato = EstenderSinal(imediatoS, 12);
                usaRs1 = true;
                usaRs2 = true;
                escreveMemoria = true;
                break;

            case FormatoInstrucao.B:
                operacao = _decodificador.IdentificarOperacaoB(opcode, funct3);
                uint bit12 = (palavra >> 31) & 1u;
                uint bit11 = (palavra >> 7) & 1u;
                uint bits10a5 = (palavra >> 25) & 0x3Fu;
                uint bits4a1 = (palavra >> 8) & 0xFu;
                uint imediatoB = (bit12 << 12) | (bit11 << 11) | (bits10a5 << 5) | (bits4a1 << 1);
                imediato = EstenderSinal(imediatoB, 13);
                usaRs1 = true;
                usaRs2 = true;
                break;

            case FormatoInstrucao.U:
                operacao = _decodificador.IdentificarOperacaoU(opcode);
                imediato = palavra & 0xFFFFF000u;
                escreveRegistrador = true;
                break;

            case FormatoInstrucao.J:
                operacao = _decodificador.IdentificarOperacaoJ(opcode);
                uint bit20 = (palavra >> 31) & 1u;
                uint bits10a1 = (palavra >> 21) & 0x3FFu;
                uint bitJ11 = (palavra >> 20) & 1u;
                uint bits19a12 = (palavra >> 12) & 0xFFu;
                uint imediatoJ = (bit20 << 20) | (bits19a12 << 12) | (bitJ11 << 11) | (bits10a1 << 1);
                imediato = EstenderSinal(imediatoJ, 21);
                escreveRegistrador = true;
                break;

            case FormatoInstrucao.Custom:
                operacao = _decodificador.IdentificarOperacaoCustom(opcode);
                if (operacao == Operacao.Bswap && funct3 == 0 && rs2 == 0 && campoSuperior == 0)
                {
                    usaRs1 = true;
                    escreveRegistrador = true;
                }
                else
                {
                    operacao = Operacao.NaoReconhecida;
                }
                break;

            default:
                return new EstagioIDEX
                {
                    Valido = true,
                    Pc = instrucao.Pc,
                    Instrucao = palavra,
                    Formato = FormatoInstrucao.NaoReconhecido,
                    Operacao = Operacao.NaoReconhecida,
                    NomeOperacao = "ILLEGAL"
                };
        }

        if (operacao == Operacao.NaoReconhecida)
        {
            usaRs1 = false;
            usaRs2 = false;
            escreveRegistrador = false;
            leMemoria = false;
            escreveMemoria = false;
        }

        return new EstagioIDEX
        {
            Valido = true,
            Pc = instrucao.Pc,
            Instrucao = palavra,
            Formato = formato,
            Operacao = operacao,
            Rd = (int)rd,
            Rs1 = (int)rs1,
            Rs2 = (int)rs2,
            ValorRs1 = _banco.Ler((int)rs1),
            ValorRs2 = _banco.Ler((int)rs2),
            Imediato = imediato,
            UsaRs1 = usaRs1,
            UsaRs2 = usaRs2,
            EscreveRegistrador = escreveRegistrador,
            LeMemoria = leMemoria,
            EscreveMemoria = escreveMemoria,
            NomeOperacao = operacao == Operacao.NaoReconhecida ? "ILLEGAL" : operacao.ToString().ToUpperInvariant()
        };
    }

    private bool PipelineVazio() => !_ifid.Valido && !_idex.Valido && !_exmem.Valido && !_memwb.Valido;

    private static uint EstenderSinal(uint valor, int quantidadeBits)
    {
        uint mascara = (1u << quantidadeBits) - 1u;
        uint bitSinal = 1u << (quantidadeBits - 1);
        valor &= mascara;
        return (valor & bitSinal) != 0 ? valor | ~mascara : valor;
    }

    private void Registrar(string mensagem) => Log?.Invoke(mensagem);
}
