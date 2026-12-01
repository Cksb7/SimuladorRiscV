namespace SimuladorRiscV;

// Barramento de sistema com endereço de 32 bits, dados de 32 bits e controle.
internal sealed class Barramento
{
    private readonly MemoriaDados _memoria;
    private readonly ModuloEntradaSaida _entradaSaida;

    public uint Endereco { get; private set; }
    public uint Dados { get; private set; }
    public bool SinalLeitura { get; private set; }
    public bool SinalEscrita { get; private set; }
    public string UltimaOperacao { get; private set; } = "Nenhuma";
    public long TotalLeituras { get; private set; }
    public long TotalEscritas { get; private set; }

    public Barramento(MemoriaDados memoria, ModuloEntradaSaida entradaSaida)
    {
        _memoria = memoria;
        _entradaSaida = entradaSaida;
    }

    public uint LerPalavra(uint endereco)
    {
        PrepararTransferencia(endereco, leitura: true);

        RegiaoMemoria regiao = MapaMemoria.IdentificarRegiao(endereco);
        uint valor = regiao switch
        {
            RegiaoMemoria.RamPrincipal or RegiaoMemoria.Vram => _memoria.LerPalavra(endereco),
            RegiaoMemoria.Perifericos => _entradaSaida.LerPalavra(endereco),
            RegiaoMemoria.Reservada => throw new InvalidOperationException("Acesso à região reservada não permitido."),
            _ => throw new ArgumentOutOfRangeException(nameof(endereco), "Endereço fora do mapa de memória.")
        };

        Dados = valor;
        TotalLeituras++;
        UltimaOperacao = "Leitura";
        return valor;
    }

    public void EscreverPalavra(uint endereco, uint valor)
    {
        PrepararTransferencia(endereco, leitura: false);
        Dados = valor;

        RegiaoMemoria regiao = MapaMemoria.IdentificarRegiao(endereco);
        switch (regiao)
        {
            case RegiaoMemoria.RamPrincipal:
            case RegiaoMemoria.Vram:
                _memoria.EscreverPalavra(endereco, valor);
                break;

            case RegiaoMemoria.Perifericos:
                _entradaSaida.EscreverPalavra(endereco, valor);
                break;

            case RegiaoMemoria.Reservada:
                throw new InvalidOperationException("Acesso à região reservada não permitido.");

            default:
                throw new ArgumentOutOfRangeException(nameof(endereco), "Endereço fora do mapa de memória.");
        }

        TotalEscritas++;
        UltimaOperacao = "Escrita";
    }

    private void PrepararTransferencia(uint endereco, bool leitura)
    {
        Endereco = endereco;
        SinalLeitura = leitura;
        SinalEscrita = !leitura;
        UltimaOperacao = leitura ? "Leitura em andamento" : "Escrita em andamento";
    }
}
