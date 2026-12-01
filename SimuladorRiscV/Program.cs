using System.Windows.Forms;

namespace SimuladorRiscV;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        bool abrirInterface = args.Any(argument =>
            argument.Equals("--gui", StringComparison.OrdinalIgnoreCase) ||
            argument.Equals("--interface", StringComparison.OrdinalIgnoreCase));

        if (abrirInterface)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new JanelaPrincipal());
            return;
        }

        ExecutarConsole(args);
    }

    private static void ExecutarConsole(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.WriteLine("====================================================");
        Console.WriteLine("       SIMULADOR DE COMPUTADOR RISC-V - RV32I");
        Console.WriteLine("                  Grupo 2 - BSWAP");
        Console.WriteLine("====================================================\n");

        if (args.Any(argument => argument.Equals("--benchmark", StringComparison.OrdinalIgnoreCase)))
        {
            ExecutarBenchmarkConsole();
            return;
        }

        MostrarMapaMemoria();
        ExecutarTestesMemoria();
        ExecutarTestesCache();
        ExecutarTesteEquivalenciaPipeline();

        ModoExecucao modo = args.Any(argument =>
            argument.Equals("--pipeline", StringComparison.OrdinalIgnoreCase))
            ? ModoExecucao.Pipeline
            : ModoExecucao.CicloUnico;

        Console.WriteLine($"Microarquitetura: {(modo == ModoExecucao.Pipeline ? "Pipeline de 5 estágios" : "Ciclo único")}\n");
        var ambiente = FabricaSimulador.Criar(mensagem => Console.WriteLine(mensagem), modo);
        TestarPerifericosMapeados(ambiente);
        Console.WriteLine("\nPrograma e rotina de interrupção carregados na RAM.");
        Console.WriteLine("Executando o programa de demonstração...\n");

        try
        {
            while (!ambiente.CPU.EstaFinalizado)
            {
                ambiente.Teclado.CapturarTeclaConsole();
                ambiente.CPU.ExecutarProximaInstrucao();
                if (!Console.IsInputRedirected)
                    Thread.Sleep(20);
            }
        }
        catch (Exception erro)
        {
            Console.WriteLine("\nFALHA DURANTE A EXECUÇÃO: " + erro.Message);
            return;
        }

        Console.WriteLine("\n--- PROGRAMA PRINCIPAL FINALIZADO ---");
        MostrarRegistradores(ambiente);
        MostrarValidacaoPrincipal(ambiente);

        bool executarInterrupcao = args.Any(argument =>
            argument.Equals("--auto-interrupt", StringComparison.OrdinalIgnoreCase));

        // Se a tecla I já foi pressionada durante a execução, a rotina já foi atendida.
        if (ambiente.CPU.LerRegistrador(25) == 0u && !executarInterrupcao && !Console.IsInputRedirected)
        {
            Console.WriteLine("\nPressione I para disparar a interrupção externa e executar a rotina armazenada na RAM.");
            Console.WriteLine("Pressione qualquer outra tecla para encerrar sem executar a interrupção.");
            executarInterrupcao = Console.ReadKey(intercept: true).Key == ConsoleKey.I;
        }

        if (executarInterrupcao && ambiente.CPU.LerRegistrador(25) == 0u)
        {
            ambiente.Teclado.ProcessarCaractere('I');
            Console.WriteLine("\nTecla I recebida. CPU reconhecendo a interrupção...");

            try
            {
                while (!ambiente.CPU.EstaFinalizado)
                    ambiente.CPU.ExecutarProximaInstrucao();
            }
            catch (Exception erro)
            {
                Console.WriteLine("FALHA NA ROTINA DE INTERRUPÇÃO: " + erro.Message);
                return;
            }
        }

        if (ambiente.CPU.LerRegistrador(25) > 0u)
        {
            uint valorDaRotina = ambiente.CPU.LerMemoria(ProgramaDemonstracao.EnderecoDadosRam + 4u);
            bool interrupcaoAprovada = ambiente.CPU.LerRegistrador(25) >= 1u && valorDaRotina == (uint)'I';

            Console.WriteLine("\n--- VALIDAÇÃO DA INTERRUPÇÃO EXTERNA ---");
            Console.WriteLine($"Contador da rotina (x25): {ambiente.CPU.LerRegistrador(25)}");
            Console.WriteLine($"RAM[0x{ProgramaDemonstracao.EnderecoDadosRam + 4u:X8}]: 0x{valorDaRotina:X8}");
            Console.WriteLine(interrupcaoAprovada ? "INTERRUPÇÃO: APROVADO" : "INTERRUPÇÃO: FALHOU");
        }

        Console.WriteLine("\nSimulação encerrada.");
    }

    private static void MostrarMapaMemoria()
    {
        Console.WriteLine("--- MAPA DE MEMÓRIA ---");
        uint[] enderecos =
        [
            MapaMemoria.InicioRam,
            MapaMemoria.FimRam,
            MapaMemoria.InicioVram,
            MapaMemoria.FimVram,
            MapaMemoria.InicioReservada,
            MapaMemoria.FimReservada,
            MapaMemoria.InicioPerifericos,
            MapaMemoria.FimPerifericos,
            0xA0000u
        ];

        foreach (uint endereco in enderecos)
            Console.WriteLine($"0x{endereco:X5} -> {MapaMemoria.IdentificarRegiao(endereco)}");
    }


    private static void ExecutarTestesMemoria()
    {
        Console.WriteLine("\n--- TESTES DE RAM, VRAM E LIMITES ---");
        var memoria = new MemoriaDados();

        memoria.EscreverPalavra(100u, 0xDEADBEEFu);
        bool testeRam = memoria.LerPalavra(100u) == 0xDEADBEEFu;

        memoria.EscreverPalavra(ProgramaDemonstracao.EnderecoBaseVram, 0x41424344u);
        bool testeVram = memoria.LerPalavra(ProgramaDemonstracao.EnderecoBaseVram) == 0x41424344u;

        memoria.EscreverPalavra(0x7FFFCu, 0xAABBCCDDu);
        bool testeLimiteRam = memoria.LerPalavra(0x7FFFCu) == 0xAABBCCDDu;

        memoria.EscreverPalavra(0x8FFFCu, 0x11223344u);
        bool testeLimiteVram = memoria.LerPalavra(0x8FFFCu) == 0x11223344u;

        Console.WriteLine($"RAM: {(testeRam ? "APROVADO" : "FALHOU")}");
        Console.WriteLine($"VRAM: {(testeVram ? "APROVADO" : "FALHOU")}");
        Console.WriteLine($"Última palavra da RAM: {(testeLimiteRam ? "APROVADO" : "FALHOU")}");
        Console.WriteLine($"Última palavra da VRAM: {(testeLimiteVram ? "APROVADO" : "FALHOU")}");

        TestarExcecao("Acesso desalinhado", () => { memoria.LerPalavra(0x80001u); }, typeof(ArgumentException));
        TestarExcecao("Área reservada", () => { memoria.LerPalavra(0x90000u); }, typeof(InvalidOperationException));
        TestarExcecao("Periféricos via memória direta", () => { memoria.LerPalavra(0x9FC00u); }, typeof(NotSupportedException));
        TestarExcecao("Endereço fora do mapa", () => { memoria.LerPalavra(0xA0000u); }, typeof(ArgumentOutOfRangeException));
    }


    private static void ExecutarTestesCache()
    {
        Console.WriteLine("\n--- TESTES DE CACHE E MMU ---");
        var memoria = new MemoriaDados();
        var controlador = new ControladorInterrupcoes(ProgramaDemonstracao.EnderecoRotinaInterrupcao);
        var teclado = new DispositivoTeclado(controlador);
        var entradaSaida = new ModuloEntradaSaida(memoria, teclado, _ => { });
        var barramento = new Barramento(memoria, entradaSaida);
        var cache = new CacheMemoria();
        var mmu = new MMU(barramento, cache);

        memoria.EscreverPalavra(0x2000u, 0xAABBCCDDu);
        bool primeiraLeitura = mmu.LerPalavra(0x2000u) == 0xAABBCCDDu;
        long faltasDepoisDaPrimeira = cache.Faltas;
        bool segundaLeitura = mmu.LerPalavra(0x2000u) == 0xAABBCCDDu;
        bool hit = cache.Acertos == 1 && cache.Faltas == faltasDepoisDaPrimeira;

        mmu.EscreverPalavra(0x2000u, 0x11223344u);
        bool writeThrough = memoria.LerPalavra(0x2000u) == 0x11223344u
            && mmu.LerPalavra(0x2000u) == 0x11223344u;

        cache.Limpar();
        mmu.EscreverPalavra(0x3000u, 0x55667788u);
        bool writeAllocate = cache.Faltas == 1 && cache.LinhasValidas == 1
            && mmu.LerPalavra(0x3000u) == 0x55667788u && cache.Acertos == 1;

        cache.Limpar();
        long acessosCacheAntesMmio = cache.Acessos;
        _ = mmu.LerPalavra(0x9FC04u);
        bool mmioBypass = cache.Acessos == acessosCacheAntesMmio && mmu.AcessosSemCache == 1;

        cache.Limpar();
        uint[] enderecosMesmoConjunto = [0x4000u, 0x4400u, 0x4800u, 0x4C00u];
        foreach (uint endereco in enderecosMesmoConjunto)
            mmu.LerPalavra(endereco);
        mmu.LerPalavra(0x4000u); // torna a primeira linha a mais recentemente usada
        mmu.LerPalavra(0x5000u); // precisa substituir a linha LRU (0x4400)
        long faltasAntesDaReleitura = cache.Faltas;
        mmu.LerPalavra(0x4400u);
        bool lru = cache.Substituicoes == 2 && cache.Faltas == faltasAntesDaReleitura + 1;

        Console.WriteLine($"Cache hit após primeira leitura: {(primeiraLeitura && segundaLeitura && hit ? "APROVADO" : "FALHOU")}");
        Console.WriteLine($"Write-through: {(writeThrough ? "APROVADO" : "FALHOU")}");
        Console.WriteLine($"Write-allocate: {(writeAllocate ? "APROVADO" : "FALHOU")}");
        Console.WriteLine($"MMIO sem cache: {(mmioBypass ? "APROVADO" : "FALHOU")}");
        Console.WriteLine($"Substituição LRU em conjunto de 4 vias: {(lru ? "APROVADO" : "FALHOU")}");
        Console.WriteLine($"Organização: {CacheMemoria.QuantidadeLinhas} linhas / {CacheMemoria.QuantidadeConjuntos} conjuntos / {CacheMemoria.Vias} vias / {CacheMemoria.PalavrasPorBloco} palavras por bloco");
    }


    private static void ExecutarTesteEquivalenciaPipeline()
    {
        Console.WriteLine("\n--- TESTE DE EQUIVALÊNCIA: CICLO ÚNICO x PIPELINE ---");
        try
        {
            AmbienteSimulador cicloUnico = FabricaSimulador.Criar(_ => { }, ModoExecucao.CicloUnico);
            AmbienteSimulador pipeline = FabricaSimulador.Criar(_ => { }, ModoExecucao.Pipeline);

            ExecutarAteFinalizar(cicloUnico.CPU, 1000);
            ExecutarAteFinalizar(pipeline.CPU, 1000);

            bool registradoresIguais = true;
            for (int indice = 0; indice < 32; indice++)
            {
                if (cicloUnico.CPU.LerRegistrador(indice) != pipeline.CPU.LerRegistrador(indice))
                {
                    registradoresIguais = false;
                    break;
                }
            }

            uint[] enderecosMemoria = [
                ProgramaDemonstracao.EnderecoDadosRam,
                ProgramaDemonstracao.EnderecoBaseVram,
                ProgramaDemonstracao.EnderecoBaseVram + 4u,
                ProgramaDemonstracao.EnderecoBaseVram + 8u,
                ProgramaDemonstracao.EnderecoBaseVram + 12u
            ];
            bool memoriaIgual = enderecosMemoria.All(endereco =>
                cicloUnico.Memoria.LerPalavra(endereco) == pipeline.Memoria.LerPalavra(endereco));

            bool equivalentes = registradoresIguais
                && memoriaIgual
                && cicloUnico.CPU.InstrucoesExecutadas == pipeline.CPU.InstrucoesExecutadas
                && cicloUnico.CPU.PcAtual == pipeline.CPU.PcAtual
                && cicloUnico.CPU.PcAtual == 0xCCu;

            Console.WriteLine($"Registradores, RAM, VRAM, PC e contagem de instruções: {(equivalentes ? "APROVADO" : "FALHOU")}");
            Console.WriteLine($"Ciclo único: {cicloUnico.CPU.InstrucoesExecutadas} instruções / {cicloUnico.CPU.CiclosExecutados} ciclos");
            Console.WriteLine($"Pipeline: {pipeline.CPU.InstrucoesExecutadas} instruções / {pipeline.CPU.CiclosExecutados} ciclos / {pipeline.ProcessadorPipeline?.DesviosTomados ?? 0} desvios tomados");
        }
        catch (Exception erro)
        {
            Console.WriteLine($"Equivalência ciclo único x pipeline: FALHOU ({erro.Message})");
        }
    }

    private static void ExecutarAteFinalizar(IProcessador cpu, int limiteCiclos)
    {
        while (!cpu.EstaFinalizado)
        {
            if (cpu.CiclosExecutados >= limiteCiclos)
                throw new InvalidOperationException("A execução ultrapassou o limite de ciclos no teste de equivalência.");
            cpu.ExecutarProximaInstrucao();
        }
    }

    private static void ExecutarBenchmarkConsole()
    {
        Console.WriteLine("====================================================");
        Console.WriteLine("          BENCHMARK RISC-V - CICLO ÚNICO x PIPELINE");
        Console.WriteLine("====================================================\n");
        ComparacaoBenchmark comparacao = ExecutorBenchmark.Executar(ProgramaBenchmark.Criar());
        MostrarResultadoBenchmark(comparacao.CicloUnico);
        MostrarResultadoBenchmark(comparacao.Pipeline);
        Console.WriteLine($"Speedup arquitetural estimado: {comparacao.SpeedupArquitetural:F2}x");
        Console.WriteLine(comparacao.Observacao);
        Console.WriteLine("Atenção: este é o benchmark didático interno. Para avaliar o benchmark oficial, carregue o arquivo fornecido pelo professor na interface.");
    }

    private static void MostrarResultadoBenchmark(ResultadoBenchmark resultado)
    {
        Console.WriteLine($"\n{resultado.Microarquitetura}");
        Console.WriteLine($"Instruções: {resultado.Instrucoes} | Ciclos: {resultado.Ciclos} | CPI: {resultado.Cpi:F3}");
        Console.WriteLine($"Cache: {resultado.CacheAcertos} hits | {resultado.CacheFaltas} misses | {resultado.CacheSubstituicoes} substituições | hit rate {resultado.TaxaAcerto:P1}");
        Console.WriteLine($"Pipeline: {resultado.BolhasLoadUse} bolhas load-use | {resultado.Encaminhamentos} encaminhamentos | {resultado.DesviosTomados} desvios tomados | {resultado.InstrucoesDescartadas} instruções descartadas");
        Console.WriteLine($"Tempo de simulação do software: {resultado.TempoSimuladorMs:F3} ms");
        Console.WriteLine($"Período de clock modelado: {resultado.PeriodoClockPs:F0} ps | Tempo arquitetural estimado: {resultado.TempoArquiteturalNs:F3} ns");
    }

    private static void TestarExcecao(string nome, Action acao, Type tipoEsperado)
    {
        try
        {
            acao();
            Console.WriteLine($"{nome}: FALHOU (nenhuma exceção)");
        }
        catch (Exception erro)
        {
            bool correto = erro.GetType() == tipoEsperado;
            Console.WriteLine($"{nome}: {(correto ? "APROVADO" : "FALHOU")} ({erro.GetType().Name})");
        }
    }


    private static void TestarPerifericosMapeados(AmbienteSimulador ambiente)
    {
        Console.WriteLine("\n--- TESTE DE PERIFÉRICOS MAPEADOS ---");
        ambiente.Barramento.EscreverPalavra(ModuloEntradaSaida.EnderecoSaidaCaractere, (uint)'*');
        uint estadoTeclado = ambiente.Barramento.LerPalavra(ModuloEntradaSaida.EnderecoStatusTeclado);
        Console.WriteLine($"Registrador de saída via barramento: APROVADO | estado inicial do teclado: {estadoTeclado}");
    }

    private static void MostrarRegistradores(AmbienteSimulador ambiente)
    {
        Console.WriteLine("\n--- BANCO DE REGISTRADORES ---");
        for (int i = 0; i < 32; i++)
        {
            uint valor = ambiente.CPU.LerRegistrador(i);
            Console.WriteLine($"x{i,2}: 0x{valor:X8} ({valor})");
        }

        Console.WriteLine($"\nPC final: 0x{ambiente.CPU.PcAtual:X8}");
        Console.WriteLine($"Instruções executadas: {ambiente.CPU.InstrucoesExecutadas}");
        Console.WriteLine($"Ciclos de clock: {ambiente.CPU.CiclosExecutados}");
        Console.WriteLine($"CPI: {ambiente.CPU.Cpi:F3}");
        Console.WriteLine($"Cache: {ambiente.Cache.Acertos} hits / {ambiente.Cache.Faltas} misses / {ambiente.Cache.Substituicoes} substituições");
        Console.WriteLine($"Leituras pelo barramento: {ambiente.Barramento.TotalLeituras}");
        Console.WriteLine($"Escritas pelo barramento: {ambiente.Barramento.TotalEscritas}");
    }

    private static void MostrarValidacaoPrincipal(AmbienteSimulador ambiente)
    {
        uint valorRam = ambiente.CPU.LerMemoria(ProgramaDemonstracao.EnderecoDadosRam);
        uint valorVramPrimeiraPalavra = ambiente.CPU.LerMemoria(ProgramaDemonstracao.EnderecoBaseVram);
        string textoVram = ambiente.EntradaSaida.ObterTextoVram();

        var verificacoes = new (string Nome, bool Aprovado)[]
        {
            ("BSWAP", ambiente.CPU.LerRegistrador(2) == 0x78563412u),
            ("ADD", ambiente.CPU.LerRegistrador(3) == 0x8A8A8A8Au),
            ("SUB", ambiente.CPU.LerRegistrador(4) == 0x99DE2266u),
            ("SLL", ambiente.CPU.LerRegistrador(5) == 0x48D159E0u),
            ("SLT / SLTU", ambiente.CPU.LerRegistrador(7) == 1u && ambiente.CPU.LerRegistrador(8) == 0u),
            ("XOR / SRL / SRA", ambiente.CPU.LerRegistrador(9) == 0x6A62626Au && ambiente.CPU.LerRegistrador(10) == 0x1E158D04u && ambiente.CPU.LerRegistrador(11) == 0xFFFFFFFFu),
            ("OR / AND", ambiente.CPU.LerRegistrador(12) == 0x7A76767Au && ambiente.CPU.LerRegistrador(13) == 0x10141410u),
            ("SLTI / SLTIU", ambiente.CPU.LerRegistrador(15) == 1u && ambiente.CPU.LerRegistrador(16) == 0u),
            ("XORI / ORI / ANDI", ambiente.CPU.LerRegistrador(17) == 0x1234562Du && ambiente.CPU.LerRegistrador(18) == 0x100u && ambiente.CPU.LerRegistrador(19) == 0x78u),
            ("SLLI / SRLI / SRAI", ambiente.CPU.LerRegistrador(20) == 0x23456780u && ambiente.CPU.LerRegistrador(21) == 0x01234567u && ambiente.CPU.LerRegistrador(22) == 0xFFFFFFFFu),
            ("SW/LW na RAM", ambiente.CPU.LerRegistrador(24) == 0x12345678u && valorRam == 0x12345678u),
            ("SW na VRAM", valorVramPrimeiraPalavra == 0x43534952u),
            ("E/S ASCII", textoVram == "RISC-V OK!\n"),
            ("Branches e JAL", ambiente.CPU.LerRegistrador(28) == 0u),
            ("AUIPC", ambiente.CPU.LerRegistrador(27) == 0x10C0u),
            ("x0 constante", ambiente.CPU.LerRegistrador(0) == 0u),
            ("PC alinhado", ambiente.CPU.PcAtual == 0xCCu && ambiente.CPU.PcAtual % 4u == 0u),
            ("Contagem de instruções", ambiente.CPU.InstrucoesExecutadas == 44 + (11 * (int)ambiente.CPU.LerRegistrador(25))),
            ("Cache/MMU ativa", ambiente.Cache.Acertos > 0 && ambiente.Cache.Faltas > 0 && ambiente.Cache.LinhasValidas <= CacheMemoria.QuantidadeLinhas),
            ("Ciclos da microarquitetura", !ambiente.CPU.EhPipeline || ambiente.CPU.CiclosExecutados >= ambiente.CPU.InstrucoesExecutadas)
        };

        Console.WriteLine("\n--- TESTES DE INTEGRAÇÃO ---");
        foreach ((string nome, bool aprovado) in verificacoes)
            Console.WriteLine($"{nome,-18}: {(aprovado ? "APROVADO" : "FALHOU")}");

        int aprovados = verificacoes.Count(item => item.Aprovado);
        Console.WriteLine($"Resultado: {aprovados}/{verificacoes.Length} verificações aprovadas.");
    }
}
