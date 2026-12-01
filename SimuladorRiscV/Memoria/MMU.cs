namespace SimuladorRiscV;

// Unidade de gerenciamento da memória: aplica o mapeamento da cache e decide
// quando buscar blocos no barramento. Endereços de periféricos nunca são cacheados.
internal sealed class MMU
{
    private readonly Barramento _barramento;

    public CacheMemoria Cache { get; }
    public long AcessosSemCache { get; private set; }

    public MMU(Barramento barramento, CacheMemoria cache)
    {
        _barramento = barramento;
        Cache = cache;
    }

    public uint LerPalavra(uint endereco)
    {
        ValidarAlinhamento(endereco);
        RegiaoMemoria regiao = MapaMemoria.IdentificarRegiao(endereco);

        if (!PodeUsarCache(regiao))
        {
            AcessosSemCache++;
            return _barramento.LerPalavra(endereco);
        }

        int deslocamento = CacheMemoria.DecodificarEndereco(endereco).DeslocamentoPalavra;
        LinhaCache? linha = Cache.BuscarLinha(endereco);
        if (linha is not null)
            return linha.Palavras[deslocamento];

        linha = CarregarBloco(endereco);
        return linha.Palavras[deslocamento];
    }

    public void EscreverPalavra(uint endereco, uint valor)
    {
        ValidarAlinhamento(endereco);
        RegiaoMemoria regiao = MapaMemoria.IdentificarRegiao(endereco);

        if (!PodeUsarCache(regiao))
        {
            AcessosSemCache++;
            _barramento.EscreverPalavra(endereco, valor);
            return;
        }

        int deslocamento = CacheMemoria.DecodificarEndereco(endereco).DeslocamentoPalavra;
        LinhaCache? linha = Cache.BuscarLinha(endereco);
        linha ??= CarregarBloco(endereco); // Write-allocate.

        linha.Palavras[deslocamento] = valor;
        Cache.RegistrarUso(linha);
        _barramento.EscreverPalavra(endereco, valor); // Write-through.
    }

    public void InvalidarEndereco(uint endereco)
    {
        RegiaoMemoria regiao = MapaMemoria.IdentificarRegiao(endereco);
        if (PodeUsarCache(regiao))
            Cache.InvalidarEndereco(endereco);
    }

    public void LimparCache() => Cache.Limpar();

    private LinhaCache CarregarBloco(uint endereco)
    {
        uint enderecoBase = endereco & ~(uint)(CacheMemoria.BytesPorBloco - 1);
        var palavras = new uint[CacheMemoria.PalavrasPorBloco];

        for (int indice = 0; indice < palavras.Length; indice++)
        {
            uint enderecoPalavra = enderecoBase + (uint)(indice * CacheMemoria.BytesPorPalavra);
            palavras[indice] = _barramento.LerPalavra(enderecoPalavra);
        }

        return Cache.InstalarBloco(enderecoBase, palavras);
    }

    private static bool PodeUsarCache(RegiaoMemoria regiao) =>
        regiao is RegiaoMemoria.RamPrincipal or RegiaoMemoria.Vram;

    private static void ValidarAlinhamento(uint endereco)
    {
        if (endereco % CacheMemoria.BytesPorPalavra != 0)
            throw new ArgumentException("Endereço inválido: acesso desalinhado.", nameof(endereco));
    }
}
