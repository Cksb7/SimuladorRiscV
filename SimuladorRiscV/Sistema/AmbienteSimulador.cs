namespace SimuladorRiscV;

internal sealed class AmbienteSimulador
{
    public MemoriaDados Memoria { get; }
    public ModuloEntradaSaida EntradaSaida { get; }
    public ControladorInterrupcoes ControladorInterrupcoes { get; }
    public DispositivoTeclado Teclado { get; }
    public Barramento Barramento { get; }
    public CacheMemoria Cache { get; }
    public MMU MMU { get; }
    public BancoRegistradores BancoRegistradores { get; }
    public ContadorPrograma ContadorPrograma { get; }
    public IProcessador CPU { get; }
    public Processador? ProcessadorCicloUnico { get; }
    public ProcessadorPipeline? ProcessadorPipeline { get; }
    public ModoExecucao Modo { get; }
    public uint[] Programa { get; }

    public AmbienteSimulador(
        MemoriaDados memoria,
        ModuloEntradaSaida entradaSaida,
        ControladorInterrupcoes controladorInterrupcoes,
        DispositivoTeclado teclado,
        Barramento barramento,
        CacheMemoria cache,
        MMU mmu,
        BancoRegistradores bancoRegistradores,
        ContadorPrograma contadorPrograma,
        IProcessador cpu,
        ModoExecucao modo,
        uint[] programa)
    {
        Memoria = memoria;
        EntradaSaida = entradaSaida;
        ControladorInterrupcoes = controladorInterrupcoes;
        Teclado = teclado;
        Barramento = barramento;
        Cache = cache;
        MMU = mmu;
        BancoRegistradores = bancoRegistradores;
        ContadorPrograma = contadorPrograma;
        CPU = cpu;
        ProcessadorCicloUnico = cpu as Processador;
        ProcessadorPipeline = cpu as ProcessadorPipeline;
        Modo = modo;
        Programa = programa;
    }
}
