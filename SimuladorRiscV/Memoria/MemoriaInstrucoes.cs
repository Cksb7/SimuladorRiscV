namespace SimuladorRiscV;

// Adaptador de leitura de instruções. A versão atual usa a RAM principal;
// o construtor com uint[] é mantido para compatibilidade com testes antigos.
internal sealed class MemoriaInstrucoes
{
    private readonly uint[]? _instrucoesAntigas;
    private readonly MemoriaDados? _memoriaPrincipal;

    public MemoriaInstrucoes(uint[] instrucoes)
    {
        _instrucoesAntigas = instrucoes ?? throw new ArgumentNullException(nameof(instrucoes));
    }

    public MemoriaInstrucoes(MemoriaDados memoriaPrincipal)
    {
        _memoriaPrincipal = memoriaPrincipal ?? throw new ArgumentNullException(nameof(memoriaPrincipal));
    }

    public uint Ler(uint endereco)
    {
        if (endereco % 4 != 0)
            throw new ArgumentException("Endereço de instrução desalinhado.", nameof(endereco));

        if (_memoriaPrincipal is not null)
            return _memoriaPrincipal.LerPalavra(endereco);

        uint indice = endereco / 4;
        if (_instrucoesAntigas is null || indice >= (uint)_instrucoesAntigas.Length)
            throw new ArgumentOutOfRangeException(nameof(endereco));

        return _instrucoesAntigas[(int)indice];
    }
}
