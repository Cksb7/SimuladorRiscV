namespace SimuladorRiscV;

internal sealed class LinhaCache
{
    public bool Valida { get; set; }
    public uint Tag { get; set; }
    public uint EnderecoBaseBloco { get; set; }
    public uint[] Palavras { get; } = new uint[CacheMemoria.PalavrasPorBloco];
    public long UltimoUso { get; set; }
}

internal sealed record LinhaCacheSnapshot(
    int Conjunto,
    int Via,
    bool Valida,
    uint Tag,
    uint EnderecoBaseBloco,
    uint Palavra0,
    uint Palavra1,
    uint Palavra2,
    uint Palavra3,
    long UltimoUso);

