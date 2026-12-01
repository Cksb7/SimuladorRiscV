namespace SimuladorRiscV;

// Cache de dados/instruções com 256 linhas, 4 vias e blocos de 16 bytes.
// A substituição LRU escolhe a linha válida que ficou mais tempo sem uso.
internal sealed class CacheMemoria
{
    public const int QuantidadeLinhas = 256;
    public const int Vias = 4;
    public const int QuantidadeConjuntos = QuantidadeLinhas / Vias;
    public const int PalavrasPorBloco = 4;
    public const int BytesPorPalavra = 4;
    public const int BytesPorBloco = PalavrasPorBloco * BytesPorPalavra;

    private readonly LinhaCache[][] _conjuntos;
    private long _relogio;

    public long Acessos { get; private set; }
    public long Acertos { get; private set; }
    public long Faltas { get; private set; }
    public long Substituicoes { get; private set; }
    public int LinhasValidas => _conjuntos.Sum(conjunto => conjunto.Count(linha => linha.Valida));
    public double TaxaAcerto => Acessos == 0 ? 0 : (double)Acertos / Acessos;
    public double TaxaFalta => Acessos == 0 ? 0 : (double)Faltas / Acessos;

    public CacheMemoria()
    {
        _conjuntos = new LinhaCache[QuantidadeConjuntos][];
        for (int conjunto = 0; conjunto < QuantidadeConjuntos; conjunto++)
        {
            _conjuntos[conjunto] = new LinhaCache[Vias];
            for (int via = 0; via < Vias; via++)
                _conjuntos[conjunto][via] = new LinhaCache();
        }
    }

    public LinhaCache? BuscarLinha(uint endereco)
    {
        Acessos++;
        var partes = DecodificarEndereco(endereco);
        int indiceConjunto = partes.Conjunto;
        uint tag = partes.Tag;

        foreach (LinhaCache linha in _conjuntos[indiceConjunto])
        {
            if (!linha.Valida || linha.Tag != tag)
                continue;

            Acertos++;
            linha.UltimoUso = ++_relogio;
            return linha;
        }

        Faltas++;
        return null;
    }

    public LinhaCache InstalarBloco(uint enderecoBase, IReadOnlyList<uint> palavras)
    {
        if (palavras.Count != PalavrasPorBloco)
            throw new ArgumentException($"Um bloco deve conter exatamente {PalavrasPorBloco} palavras.", nameof(palavras));

        var partes = DecodificarEndereco(enderecoBase);
        int indiceConjunto = partes.Conjunto;
        uint tag = partes.Tag;
        LinhaCache[] conjunto = _conjuntos[indiceConjunto];
        LinhaCache? vitima = conjunto.FirstOrDefault(linha => !linha.Valida);

        if (vitima is null)
        {
            vitima = conjunto.MinBy(linha => linha.UltimoUso)!;
            Substituicoes++;
        }

        vitima.Valida = true;
        vitima.Tag = tag;
        vitima.EnderecoBaseBloco = enderecoBase;
        for (int indice = 0; indice < PalavrasPorBloco; indice++)
            vitima.Palavras[indice] = palavras[indice];
        vitima.UltimoUso = ++_relogio;

        return vitima;
    }

    public void RegistrarUso(LinhaCache linha)
    {
        linha.UltimoUso = ++_relogio;
    }

    public IReadOnlyList<LinhaCacheSnapshot> ObterSnapshot()
    {
        var resultado = new List<LinhaCacheSnapshot>(QuantidadeLinhas);
        for (int conjunto = 0; conjunto < QuantidadeConjuntos; conjunto++)
        {
            for (int via = 0; via < Vias; via++)
            {
                LinhaCache linha = _conjuntos[conjunto][via];
                resultado.Add(new LinhaCacheSnapshot(
                    conjunto,
                    via,
                    linha.Valida,
                    linha.Tag,
                    linha.EnderecoBaseBloco,
                    linha.Palavras[0],
                    linha.Palavras[1],
                    linha.Palavras[2],
                    linha.Palavras[3],
                    linha.UltimoUso));
            }
        }

        return resultado;
    }

    public void InvalidarEndereco(uint endereco)
    {
        var partes = DecodificarEndereco(endereco);
        int indiceConjunto = partes.Conjunto;
        uint tag = partes.Tag;
        foreach (LinhaCache linha in _conjuntos[indiceConjunto])
        {
            if (linha.Valida && linha.Tag == tag)
                linha.Valida = false;
        }
    }

    public void Limpar(bool zerarEstatisticas = true)
    {
        foreach (LinhaCache[] conjunto in _conjuntos)
        {
            foreach (LinhaCache linha in conjunto)
            {
                linha.Valida = false;
                linha.Tag = 0;
                linha.EnderecoBaseBloco = 0;
                linha.UltimoUso = 0;
                Array.Clear(linha.Palavras, 0, linha.Palavras.Length);
            }
        }

        _relogio = 0;
        if (zerarEstatisticas)
        {
            Acessos = 0;
            Acertos = 0;
            Faltas = 0;
            Substituicoes = 0;
        }
    }

    public static (int Conjunto, uint Tag, int DeslocamentoPalavra) DecodificarEndereco(uint endereco)
    {
        uint numeroBloco = endereco / BytesPorBloco;
        int conjunto = (int)(numeroBloco % QuantidadeConjuntos);
        uint tag = numeroBloco / QuantidadeConjuntos;
        int deslocamentoPalavra = (int)((endereco % BytesPorBloco) / BytesPorPalavra);
        return (conjunto, tag, deslocamentoPalavra);
    }
}
