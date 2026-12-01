using System.Text;

namespace SimuladorRiscV;

// E/S programada da VRAM e registradores simples de E/S mapeada em memória.
internal sealed class ModuloEntradaSaida
{
    public const int IntervaloSaida = 10;
    public const uint EnderecoSaidaCaractere = 0x9FC00u;
    public const uint EnderecoStatusTeclado = 0x9FC04u;
    public const uint EnderecoUltimaTecla = 0x9FC08u;
    public const uint EnderecoStatusInterrupcao = 0x9FC0Cu;

    private readonly MemoriaDados _memoria;
    private readonly DispositivoTeclado _teclado;
    private readonly Action<string> _saida;

    public ModuloEntradaSaida(
        MemoriaDados memoria,
        DispositivoTeclado teclado,
        Action<string>? saida = null)
    {
        _memoria = memoria;
        _teclado = teclado;
        _saida = saida ?? (mensagem => Console.WriteLine(mensagem));
    }

    public uint LerPalavra(uint endereco)
    {
        return endereco switch
        {
            EnderecoStatusTeclado => _teclado.LerStatus(),
            EnderecoUltimaTecla => _teclado.LerUltimaTecla(),
            EnderecoStatusInterrupcao => _teclado.LerStatusInterrupcao(),
            _ => throw new ArgumentOutOfRangeException(nameof(endereco), "Registrador de periférico não reconhecido.")
        };
    }

    public void EscreverPalavra(uint endereco, uint valor)
    {
        if (endereco != EnderecoSaidaCaractere)
            throw new ArgumentOutOfRangeException(nameof(endereco), "Registrador de periférico não reconhecido.");

        char caractere = (char)(valor & 0xFFu);
        _saida($"[E/S mapeada] {caractere}");
    }

    public void VerificarSaidaProgramada(int instrucoesExecutadas)
    {
        if (instrucoesExecutadas <= 0 || instrucoesExecutadas % IntervaloSaida != 0)
            return;

        string texto = ObterTextoVram();
        if (string.IsNullOrEmpty(texto))
            texto = "<VRAM sem caracteres até este momento>";

        _saida($"[E/S programada | {instrucoesExecutadas} instruções] {texto}");
    }

    public string ObterTextoVram()
    {
        var texto = new StringBuilder();
        for (uint deslocamento = 0; deslocamento < 0x10000u; deslocamento++)
        {
            byte valor = _memoria.LerByte(MapaMemoria.InicioVram + deslocamento);
            if (valor == 0)
                break;

            if (valor == 9 || valor == 10 || valor == 13 || (valor >= 32 && valor <= 126))
                texto.Append((char)valor);
            else
                texto.Append('.');
        }

        return texto.ToString();
    }
}
