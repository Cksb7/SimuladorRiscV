namespace SimuladorRiscV;

internal static class FabricaSimulador
{
    public static AmbienteSimulador Criar(
        Action<string>? saida = null,
        ModoExecucao modo = ModoExecucao.CicloUnico,
        uint[]? programaPersonalizado = null,
        uint enderecoRotina = ProgramaDemonstracao.EnderecoRotinaInterrupcao)
    {
        var memoria = new MemoriaDados();
        var controlador = new ControladorInterrupcoes(enderecoRotina);
        var teclado = new DispositivoTeclado(controlador);
        var entradaSaida = new ModuloEntradaSaida(memoria, teclado, saida);
        var barramento = new Barramento(memoria, entradaSaida);
        var cache = new CacheMemoria();
        var mmu = new MMU(barramento, cache);

        var banco = new BancoRegistradores();
        var pc = new ContadorPrograma();
        var decodificador = new Decodificador();
        var ula = new ULA();

        uint[] programa = programaPersonalizado ?? ProgramaDemonstracao.CriarPrograma();
        uint[] rotina = ProgramaDemonstracao.CriarRotinaInterrupcao();

        uint fimPrograma = unchecked((uint)(programa.Length * 4));
        uint fimRotina = unchecked(enderecoRotina + (uint)(rotina.Length * 4));
        if (fimPrograma > enderecoRotina || fimRotina > MapaMemoria.FimRam + 1u)
            throw new InvalidOperationException("O programa e a rotina de interrupção não podem ocupar regiões sobrepostas ou ultrapassar a RAM.");

        // O programa e a rotina de interrupção são carregados na RAM principal.
        memoria.CarregarPalavras(0u, programa);
        memoria.CarregarPalavras(enderecoRotina, rotina);

        IProcessador cpu = modo switch
        {
            ModoExecucao.CicloUnico => new Processador(
                banco, pc, decodificador, ula, mmu, controlador, entradaSaida, fimPrograma),
            ModoExecucao.Pipeline => new ProcessadorPipeline(
                banco, pc, decodificador, ula, mmu, controlador, entradaSaida, fimPrograma,
                fimRotina),
            _ => throw new ArgumentOutOfRangeException(nameof(modo))
        };

        if (saida is not null)
            cpu.Log += saida;

        return new AmbienteSimulador(
            memoria,
            entradaSaida,
            controlador,
            teclado,
            barramento,
            cache,
            mmu,
            banco,
            pc,
            cpu,
            modo,
            programa);
    }
}
