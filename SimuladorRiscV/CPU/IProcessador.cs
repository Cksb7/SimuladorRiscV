namespace SimuladorRiscV;

// Contrato comum para permitir alternar entre as microarquiteturas de ciclo único e pipeline.
internal interface IProcessador
{
    event Action<string>? Log;

    int InstrucoesExecutadas { get; }
    int CiclosExecutados { get; }
    uint UltimoEndereco { get; }
    uint UltimaInstrucao { get; }
    string UltimaOperacao { get; }
    uint PcAtual { get; }
    bool EmInterrupcao { get; }
    bool InterrupcaoPendente { get; }
    bool EstaFinalizado { get; }
    bool EhPipeline { get; }
    double Cpi { get; }
    string[] EstagiosPipeline { get; }

    uint LerRegistrador(int indice);
    uint LerMemoria(uint endereco);
    void EscreverMemoria(uint endereco, uint valor);
    void SolicitarInterrupcao();
    bool ExecutarProximaInstrucao();
}
