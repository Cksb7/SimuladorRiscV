namespace SimuladorRiscV;

// Controlador simples de interrupções externas para fins didáticos.
internal sealed class ControladorInterrupcoes
{
    public uint EnderecoRotina { get; }
    public bool InterrupcaoPendente { get; private set; }
    public bool EmAtendimento { get; private set; }
    public uint PcRetorno { get; private set; }

    public ControladorInterrupcoes(uint enderecoRotina)
    {
        EnderecoRotina = enderecoRotina;
    }

    public void SolicitarInterrupcao()
    {
        // O controlador não enfileira uma segunda solicitação durante o atendimento atual.
        if (!EmAtendimento)
            InterrupcaoPendente = true;
    }

    public bool TentarIniciar(uint pcAtual, out uint pcRetorno)
    {
        pcRetorno = pcAtual;

        if (!InterrupcaoPendente || EmAtendimento)
            return false;

        PcRetorno = pcAtual;
        pcRetorno = PcRetorno;
        InterrupcaoPendente = false;
        EmAtendimento = true;
        return true;
    }

    public bool ConcluirSeRetornou(uint enderecoDestino)
    {
        if (!EmAtendimento || enderecoDestino != PcRetorno)
            return false;

        EmAtendimento = false;
        return true;
    }

    public void Reiniciar()
    {
        InterrupcaoPendente = false;
        EmAtendimento = false;
        PcRetorno = 0;
    }
}
