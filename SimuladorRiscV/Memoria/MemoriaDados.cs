namespace SimuladorRiscV;

// RAM e VRAM são representadas como matrizes de palavras de 32 bits.
// Cada linha representa uma palavra; as 32 colunas armazenam seus bits (0 ou 1).
// A conversão para bytes respeita a convenção little-endian do RISC-V.
internal sealed class MemoriaDados
{
    private const int BitsPorPalavra = 32;
    private const int BytesPorPalavra = 4;

    private readonly byte[,] _ram = new byte[0x20000, BitsPorPalavra];
    private readonly byte[,] _vram = new byte[0x4000, BitsPorPalavra];

    public void EscreverPalavra(uint endereco, uint valor)
    {
        RegiaoMemoria regiao = ValidarEnderecoPalavra(endereco);
        byte[,] memoria = ObterMemoria(regiao);
        int indicePalavra = ObterIndicePalavra(endereco, regiao);
        EscreverBits(memoria, indicePalavra, valor);
    }

    public uint LerPalavra(uint endereco)
    {
        RegiaoMemoria regiao = ValidarEnderecoPalavra(endereco);
        byte[,] memoria = ObterMemoria(regiao);
        int indicePalavra = ObterIndicePalavra(endereco, regiao);
        return LerBits(memoria, indicePalavra);
    }

    public void EscreverByte(uint endereco, byte valor)
    {
        RegiaoMemoria regiao = ValidarEnderecoByte(endereco);
        byte[,] memoria = ObterMemoria(regiao);
        int indiceByte = ObterIndiceByte(endereco, regiao);
        int indicePalavra = indiceByte / BytesPorPalavra;
        int deslocamento = (indiceByte % BytesPorPalavra) * 8;

        uint palavra = LerBits(memoria, indicePalavra);
        uint mascara = 0xFFu << deslocamento;
        palavra = (palavra & ~mascara) | ((uint)valor << deslocamento);
        EscreverBits(memoria, indicePalavra, palavra);
    }

    public byte LerByte(uint endereco)
    {
        RegiaoMemoria regiao = ValidarEnderecoByte(endereco);
        byte[,] memoria = ObterMemoria(regiao);
        int indiceByte = ObterIndiceByte(endereco, regiao);
        int indicePalavra = indiceByte / BytesPorPalavra;
        int deslocamento = (indiceByte % BytesPorPalavra) * 8;
        return (byte)((LerBits(memoria, indicePalavra) >> deslocamento) & 0xFFu);
    }

    public void CarregarPalavras(uint enderecoInicial, IReadOnlyList<uint> palavras)
    {
        ArgumentNullException.ThrowIfNull(palavras);

        for (int indice = 0; indice < palavras.Count; indice++)
        {
            uint endereco = unchecked(enderecoInicial + (uint)(indice * BytesPorPalavra));
            EscreverPalavra(endereco, palavras[indice]);
        }
    }

    public byte[] CopiarVram()
    {
        var resultado = new byte[0x10000];
        for (int indice = 0; indice < resultado.Length; indice++)
            resultado[indice] = LerByte(MapaMemoria.InicioVram + (uint)indice);
        return resultado;
    }

    public byte[] CopiarRam(uint enderecoInicial, int quantidade)
    {
        if (quantidade < 0)
            throw new ArgumentOutOfRangeException(nameof(quantidade));

        var resultado = new byte[quantidade];
        for (int indice = 0; indice < quantidade; indice++)
            resultado[indice] = LerByte(unchecked(enderecoInicial + (uint)indice));
        return resultado;
    }

    public void Limpar()
    {
        Array.Clear(_ram, 0, _ram.Length);
        Array.Clear(_vram, 0, _vram.Length);
    }

    private static void EscreverBits(byte[,] memoria, int linha, uint valor)
    {
        for (int coluna = 0; coluna < BitsPorPalavra; coluna++)
            memoria[linha, coluna] = (byte)((valor >> coluna) & 1u);
    }

    private static uint LerBits(byte[,] memoria, int linha)
    {
        uint valor = 0;
        for (int coluna = 0; coluna < BitsPorPalavra; coluna++)
        {
            if (memoria[linha, coluna] != 0)
                valor |= 1u << coluna;
        }
        return valor;
    }

    private byte[,] ObterMemoria(RegiaoMemoria regiao)
    {
        return regiao switch
        {
            RegiaoMemoria.RamPrincipal => _ram,
            RegiaoMemoria.Vram => _vram,
            RegiaoMemoria.Reservada => throw new InvalidOperationException("Acesso à região reservada não permitido."),
            RegiaoMemoria.Perifericos => throw new NotSupportedException("A região de periféricos deve ser acessada pelo barramento."),
            _ => throw new ArgumentOutOfRangeException(nameof(regiao), "Endereço fora do mapa de memória.")
        };
    }

    private static int ObterIndicePalavra(uint endereco, RegiaoMemoria regiao)
    {
        uint enderecoBase = regiao == RegiaoMemoria.RamPrincipal
            ? MapaMemoria.InicioRam
            : MapaMemoria.InicioVram;
        return (int)((endereco - enderecoBase) / BytesPorPalavra);
    }

    private static int ObterIndiceByte(uint endereco, RegiaoMemoria regiao)
    {
        uint enderecoBase = regiao == RegiaoMemoria.RamPrincipal
            ? MapaMemoria.InicioRam
            : MapaMemoria.InicioVram;
        return (int)(endereco - enderecoBase);
    }

    private static RegiaoMemoria ValidarEnderecoPalavra(uint endereco)
    {
        if (endereco % BytesPorPalavra != 0)
            throw new ArgumentException("Endereço inválido: acesso desalinhado.", nameof(endereco));

        RegiaoMemoria regiao = MapaMemoria.IdentificarRegiao(endereco);
        switch (regiao)
        {
            case RegiaoMemoria.RamPrincipal:
                if (endereco > MapaMemoria.FimRam - 3u)
                    throw new ArgumentOutOfRangeException(nameof(endereco), "Palavra ultrapassa os limites da RAM.");
                break;
            case RegiaoMemoria.Vram:
                if (endereco > MapaMemoria.FimVram - 3u)
                    throw new ArgumentOutOfRangeException(nameof(endereco), "Palavra ultrapassa os limites da VRAM.");
                break;
            case RegiaoMemoria.Reservada:
                throw new InvalidOperationException("Acesso à região reservada não permitido.");
            case RegiaoMemoria.Perifericos:
                throw new NotSupportedException("A região de periféricos deve ser acessada pelo barramento.");
            default:
                throw new ArgumentOutOfRangeException(nameof(endereco), "Endereço fora do mapa de memória.");
        }

        return regiao;
    }

    private static RegiaoMemoria ValidarEnderecoByte(uint endereco)
    {
        RegiaoMemoria regiao = MapaMemoria.IdentificarRegiao(endereco);
        if (regiao != RegiaoMemoria.RamPrincipal && regiao != RegiaoMemoria.Vram)
            throw new ArgumentOutOfRangeException(nameof(endereco), "Endereço não pertence à RAM ou VRAM.");
        return regiao;
    }
}
