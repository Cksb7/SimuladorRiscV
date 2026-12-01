using System.Diagnostics;

namespace SimuladorRiscV;

internal sealed record ResultadoBenchmark(
    string Microarquitetura,
    int Instrucoes,
    int Ciclos,
    double Cpi,
    long CacheAcertos,
    long CacheFaltas,
    long CacheSubstituicoes,
    int BolhasLoadUse,
    int Encaminhamentos,
    int DesviosTomados,
    int InstrucoesDescartadas,
    double TaxaAcerto,
    double TempoSimuladorMs,
    double PeriodoClockPs,
    double TempoArquiteturalNs);

internal sealed record ComparacaoBenchmark(
    ResultadoBenchmark CicloUnico,
    ResultadoBenchmark Pipeline,
    double SpeedupArquitetural,
    string Observacao);

internal static class ExecutorBenchmark
{
    // Modelo didático de atraso dos estágios, em picossegundos.
    // Deve ser substituído por valores medidos/fornecidos pelo professor se houver.
    public const double AtrasoIFPs = 180;
    public const double AtrasoIDPs = 150;
    public const double AtrasoEXPs = 180;
    public const double AtrasoMEMPs = 200;
    public const double AtrasoWBPs = 100;
    public const double SobrecargaRegistradorPipelinePs = 30;

    public static double PeriodoCicloUnicoPs =>
        AtrasoIFPs + AtrasoIDPs + AtrasoEXPs + AtrasoMEMPs + AtrasoWBPs;

    public static double PeriodoPipelinePs =>
        Math.Max(Math.Max(Math.Max(AtrasoIFPs, AtrasoIDPs), Math.Max(AtrasoEXPs, AtrasoMEMPs)), AtrasoWBPs)
        + SobrecargaRegistradorPipelinePs;

    public static ComparacaoBenchmark Executar(uint[] programa)
    {
        ArgumentNullException.ThrowIfNull(programa);
        if (programa.Length == 0)
            throw new ArgumentException("O benchmark precisa conter instruções.", nameof(programa));

        ResultadoBenchmark cicloUnico = ExecutarModo(programa, ModoExecucao.CicloUnico);
        ResultadoBenchmark pipeline = ExecutarModo(programa, ModoExecucao.Pipeline);
        double speedup = pipeline.TempoArquiteturalNs <= 0
            ? 0
            : cicloUnico.TempoArquiteturalNs / pipeline.TempoArquiteturalNs;

        string observacao = "Comparação arquitetural calculada por ciclos × período de clock. "
            + "O tempo de simulação em software é exibido separadamente e não representa o tempo físico de uma CPU.";

        return new ComparacaoBenchmark(cicloUnico, pipeline, speedup, observacao);
    }

    private static ResultadoBenchmark ExecutarModo(uint[] programa, ModoExecucao modo)
    {
        const uint enderecoRotina = 0x7F000u;
        AmbienteSimulador ambiente = FabricaSimulador.Criar(
            saida: _ => { },
            modo: modo,
            programaPersonalizado: programa,
            enderecoRotina: enderecoRotina);

        Stopwatch cronometro = Stopwatch.StartNew();
        long limiteCiclos = Math.Max(100_000L, (long)programa.Length * 20L + 10_000L);

        while (!ambiente.CPU.EstaFinalizado)
        {
            if (ambiente.CPU.CiclosExecutados >= limiteCiclos)
                throw new InvalidOperationException("O benchmark excedeu o limite de ciclos. Verifique se o programa possui um laço sem condição de término.");

            ambiente.CPU.ExecutarProximaInstrucao();
        }

        cronometro.Stop();
        double periodo = modo == ModoExecucao.CicloUnico ? PeriodoCicloUnicoPs : PeriodoPipelinePs;
        double tempoArquiteturalNs = ambiente.CPU.CiclosExecutados * periodo / 1000.0;

        return new ResultadoBenchmark(
            modo == ModoExecucao.CicloUnico ? "Ciclo único" : "Pipeline 5 estágios",
            ambiente.CPU.InstrucoesExecutadas,
            ambiente.CPU.CiclosExecutados,
            ambiente.CPU.Cpi,
            ambiente.Cache.Acertos,
            ambiente.Cache.Faltas,
            ambiente.Cache.Substituicoes,
            ambiente.ProcessadorPipeline?.BolhasPorDependencia ?? 0,
            ambiente.ProcessadorPipeline?.Encaminhamentos ?? 0,
            ambiente.ProcessadorPipeline?.DesviosTomados ?? 0,
            ambiente.ProcessadorPipeline?.InstrucoesDescartadas ?? 0,
            ambiente.Cache.TaxaAcerto,
            cronometro.Elapsed.TotalMilliseconds,
            periodo,
            tempoArquiteturalNs);
    }
}
