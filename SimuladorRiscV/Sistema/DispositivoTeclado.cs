namespace SimuladorRiscV;

// Representa o teclado externo. A tecla I solicita uma interrupção ao controlador.
internal sealed class DispositivoTeclado
{
    private readonly ControladorInterrupcoes _controlador;

    public uint UltimaTecla { get; private set; }

    public DispositivoTeclado(ControladorInterrupcoes controlador)
    {
        _controlador = controlador;
    }

    public void ProcessarTecla(ConsoleKey tecla)
    {
        UltimaTecla = (uint)tecla;

        if (tecla == ConsoleKey.I)
            _controlador.SolicitarInterrupcao();
    }

    public void ProcessarCaractere(char caractere)
    {
        UltimaTecla = caractere;

        if (char.ToUpperInvariant(caractere) == 'I')
            _controlador.SolicitarInterrupcao();
    }

    public uint LerStatus() => _controlador.InterrupcaoPendente ? 1u : 0u;

    public uint LerStatusInterrupcao() =>
        _controlador.InterrupcaoPendente || _controlador.EmAtendimento ? 1u : 0u;

    public uint LerUltimaTecla() => UltimaTecla;

    public bool CapturarTeclaConsole()
    {
        try
        {
            if (Console.IsInputRedirected || !Console.KeyAvailable)
                return false;

            ConsoleKeyInfo tecla = Console.ReadKey(intercept: true);
            ProcessarTecla(tecla.Key);
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }
}
