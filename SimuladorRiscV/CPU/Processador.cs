namespace SimuladorRiscV;

// CPU de ciclo único: cada chamada a ExecutarProximaInstrucao processa uma instrução.
internal sealed class Processador : IProcessador
{
    private readonly BancoRegistradores _banco;
    private readonly ContadorPrograma _pc;
    private readonly Decodificador _decodificador;
    private readonly ULA _ula;
    private readonly MMU _mmu;
    private readonly ControladorInterrupcoes _interrupcoes;
    private readonly ModuloEntradaSaida _entradaSaida;
    private readonly uint _fimPrograma;

    public event Action<string>? Log;

    public int InstrucoesExecutadas { get; private set; }
    public int CiclosExecutados { get; private set; }
    public bool EhPipeline => false;
    public double Cpi => InstrucoesExecutadas == 0 ? 0 : (double)CiclosExecutados / InstrucoesExecutadas;
    public string[] EstagiosPipeline => ["IF: ciclo único", "ID: —", "EX: —", "MEM: —", "WB: —"];
    public uint UltimoEndereco { get; private set; }
    public uint UltimaInstrucao { get; private set; }
    public string UltimaOperacao { get; private set; } = "Aguardando";
    public uint PcAtual => _pc.Ler();
    public bool EmInterrupcao => _interrupcoes.EmAtendimento;
    public bool InterrupcaoPendente => _interrupcoes.InterrupcaoPendente;
    public bool EstaFinalizado =>
        _pc.Ler() >= _fimPrograma &&
        !_interrupcoes.EmAtendimento &&
        !_interrupcoes.InterrupcaoPendente;

    public Processador(
        BancoRegistradores banco,
        ContadorPrograma pc,
        Decodificador decodificador,
        ULA ula,
        MMU mmu,
        ControladorInterrupcoes interrupcoes,
        ModuloEntradaSaida entradaSaida,
        uint fimPrograma)
    {
        _banco = banco;
        _pc = pc;
        _decodificador = decodificador;
        _ula = ula;
        _mmu = mmu;
        _interrupcoes = interrupcoes;
        _entradaSaida = entradaSaida;
        _fimPrograma = fimPrograma;
    }

    public uint LerRegistrador(int indice) => _banco.Ler(indice);

    public uint LerMemoria(uint endereco) => _mmu.LerPalavra(endereco);

    public void EscreverMemoria(uint endereco, uint valor) => _mmu.EscreverPalavra(endereco, valor);

    public void SolicitarInterrupcao() => _interrupcoes.SolicitarInterrupcao();

    // Retorna true quando houve entrada de interrupção ou uma instrução foi executada.
    public bool ExecutarProximaInstrucao()
    {
        // A interrupção é reconhecida entre instruções, nunca no meio de uma execução.
        if (_interrupcoes.TentarIniciar(_pc.Ler(), out uint pcRetorno))
        {
            CiclosExecutados++;
            _banco.Escrever(31, pcRetorno);
            _pc.Definir(_interrupcoes.EnderecoRotina);
            UltimaOperacao = "Entrada na rotina de interrupção";
            Registrar($"INTERRUPÇÃO: PC de retorno salvo em x31 = 0x{pcRetorno:X8}; vetor = 0x{_interrupcoes.EnderecoRotina:X8}.");
            return true;
        }

        if (EstaFinalizado)
            return false;

        CiclosExecutados++;
        uint enderecoAtual = _pc.Ler();
        uint instrucao = _mmu.LerPalavra(enderecoAtual);
        uint opcode = instrucao & 0x7Fu;
        FormatoInstrucao formato = _decodificador.IdentificarFormato(opcode);

        UltimoEndereco = enderecoAtual;
        UltimaInstrucao = instrucao;

        uint proximoPc = unchecked(enderecoAtual + 4u);
        uint destinoPc = proximoPc;
        string operacaoExecutada;

        switch (formato)
        {
            case FormatoInstrucao.R:
                operacaoExecutada = ExecutarFormatoR(instrucao, opcode);
                break;

            case FormatoInstrucao.I:
                (operacaoExecutada, destinoPc) = ExecutarFormatoI(instrucao, opcode, enderecoAtual, proximoPc);
                break;

            case FormatoInstrucao.S:
                operacaoExecutada = ExecutarFormatoS(instrucao, opcode);
                break;

            case FormatoInstrucao.B:
                (operacaoExecutada, destinoPc) = ExecutarFormatoB(instrucao, opcode, enderecoAtual, proximoPc);
                break;

            case FormatoInstrucao.U:
                operacaoExecutada = ExecutarFormatoU(instrucao, opcode, enderecoAtual);
                break;

            case FormatoInstrucao.J:
                (operacaoExecutada, destinoPc) = ExecutarFormatoJ(instrucao, opcode, enderecoAtual, proximoPc);
                break;

            case FormatoInstrucao.Custom:
                operacaoExecutada = ExecutarFormatoCustom(instrucao, opcode);
                break;

            default:
                throw new InvalidOperationException($"Opcode não reconhecido: 0x{opcode:X2} na posição 0x{enderecoAtual:X8}.");
        }

        _pc.Definir(destinoPc);
        InstrucoesExecutadas++;
        UltimaOperacao = operacaoExecutada;

        _entradaSaida.VerificarSaidaProgramada(InstrucoesExecutadas);
        Registrar($"#{InstrucoesExecutadas:D3} | PC 0x{enderecoAtual:X8} | 0x{instrucao:X8} | {formato} / {operacaoExecutada} | próximo PC 0x{destinoPc:X8}");

        if (operacaoExecutada == "JALR" && _interrupcoes.ConcluirSeRetornou(destinoPc))
            Registrar($"RETORNO DA INTERRUPÇÃO: execução retomada em 0x{destinoPc:X8}.");

        return true;
    }

    private string ExecutarFormatoR(uint instrucao, uint opcode)
    {
        uint rd = (instrucao >> 7) & 0x1Fu;
        uint funct3 = (instrucao >> 12) & 0x7u;
        uint rs1 = (instrucao >> 15) & 0x1Fu;
        uint rs2 = (instrucao >> 20) & 0x1Fu;
        uint funct7 = (instrucao >> 25) & 0x7Fu;

        Operacao operacao = _decodificador.IdentificarOperacao(opcode, funct3, funct7);
        ValidarOperacao(operacao, FormatoInstrucao.R);

        uint resultado = _ula.Executar(
            operacao,
            _banco.Ler((int)rs1),
            _banco.Ler((int)rs2));

        _banco.Escrever((int)rd, resultado);
        return operacao.ToString().ToUpperInvariant();
    }

    private (string operacao, uint destinoPc) ExecutarFormatoI(
        uint instrucao, uint opcode, uint enderecoAtual, uint proximoPc)
    {
        uint rd = (instrucao >> 7) & 0x1Fu;
        uint funct3 = (instrucao >> 12) & 0x7u;
        uint rs1 = (instrucao >> 15) & 0x1Fu;
        uint imediato12 = (instrucao >> 20) & 0xFFFu;
        uint campoSuperior = (instrucao >> 25) & 0x7Fu;
        uint imediato = EstenderSinal(imediato12, 12);

        Operacao operacao = _decodificador.IdentificarOperacaoI(opcode, funct3, campoSuperior);
        ValidarOperacao(operacao, FormatoInstrucao.I);

        uint valorRs1 = _banco.Ler((int)rs1);

        if (operacao == Operacao.Lw)
        {
            uint enderecoMemoria = unchecked(valorRs1 + imediato);
            uint valorCarregado = _mmu.LerPalavra(enderecoMemoria);
            _banco.Escrever((int)rd, valorCarregado);
            return ("LW", proximoPc);
        }

        if (operacao == Operacao.Jalr)
        {
            uint enderecoDestino = unchecked(valorRs1 + imediato) & 0xFFFFFFFEu;
            _banco.Escrever((int)rd, proximoPc);
            return ("JALR", enderecoDestino);
        }

        uint segundoOperando = operacao is Operacao.Slli or Operacao.Srli or Operacao.Srai
            ? imediato12 & 0x1Fu
            : imediato;

        uint resultado = _ula.Executar(operacao, valorRs1, segundoOperando);
        _banco.Escrever((int)rd, resultado);
        return (operacao.ToString().ToUpperInvariant(), proximoPc);
    }

    private string ExecutarFormatoS(uint instrucao, uint opcode)
    {
        uint funct3 = (instrucao >> 12) & 0x7u;
        uint rs1 = (instrucao >> 15) & 0x1Fu;
        uint rs2 = (instrucao >> 20) & 0x1Fu;
        uint imediatoSuperior = (instrucao >> 25) & 0x7Fu;
        uint imediatoInferior = (instrucao >> 7) & 0x1Fu;
        uint imediato12 = (imediatoSuperior << 5) | imediatoInferior;
        uint imediato = EstenderSinal(imediato12, 12);

        Operacao operacao = _decodificador.IdentificarOperacaoS(opcode, funct3);
        ValidarOperacao(operacao, FormatoInstrucao.S);

        uint endereco = unchecked(_banco.Ler((int)rs1) + imediato);
        uint valor = _banco.Ler((int)rs2);
        _mmu.EscreverPalavra(endereco, valor);
        return "SW";
    }

    private (string operacao, uint destinoPc) ExecutarFormatoB(
        uint instrucao, uint opcode, uint enderecoAtual, uint proximoPc)
    {
        uint funct3 = (instrucao >> 12) & 0x7u;
        uint rs1 = (instrucao >> 15) & 0x1Fu;
        uint rs2 = (instrucao >> 20) & 0x1Fu;

        uint bit12 = (instrucao >> 31) & 0x1u;
        uint bit11 = (instrucao >> 7) & 0x1u;
        uint bits10a5 = (instrucao >> 25) & 0x3Fu;
        uint bits4a1 = (instrucao >> 8) & 0xFu;

        uint imediato13 = (bit12 << 12)
            | (bit11 << 11)
            | (bits10a5 << 5)
            | (bits4a1 << 1);
        uint imediato = EstenderSinal(imediato13, 13);

        Operacao operacao = _decodificador.IdentificarOperacaoB(opcode, funct3);
        ValidarOperacao(operacao, FormatoInstrucao.B);

        uint comparacao = _ula.Executar(
            operacao,
            _banco.Ler((int)rs1),
            _banco.Ler((int)rs2));

        if (comparacao != 0)
            return (operacao.ToString().ToUpperInvariant(), unchecked(enderecoAtual + imediato));

        return (operacao.ToString().ToUpperInvariant(), proximoPc);
    }

    private string ExecutarFormatoU(uint instrucao, uint opcode, uint enderecoAtual)
    {
        uint rd = (instrucao >> 7) & 0x1Fu;
        uint imediato = instrucao & 0xFFFFF000u;
        Operacao operacao = _decodificador.IdentificarOperacaoU(opcode);
        ValidarOperacao(operacao, FormatoInstrucao.U);

        uint resultado = operacao switch
        {
            Operacao.Lui => imediato,
            Operacao.Auipc => unchecked(enderecoAtual + imediato),
            _ => throw new InvalidOperationException("Operação U não implementada.")
        };

        _banco.Escrever((int)rd, resultado);
        return operacao.ToString().ToUpperInvariant();
    }

    private (string operacao, uint destinoPc) ExecutarFormatoJ(
        uint instrucao, uint opcode, uint enderecoAtual, uint proximoPc)
    {
        uint rd = (instrucao >> 7) & 0x1Fu;
        uint bit20 = (instrucao >> 31) & 0x1u;
        uint bits10a1 = (instrucao >> 21) & 0x3FFu;
        uint bit11 = (instrucao >> 20) & 0x1u;
        uint bits19a12 = (instrucao >> 12) & 0xFFu;

        uint imediato21 = (bit20 << 20)
            | (bits19a12 << 12)
            | (bit11 << 11)
            | (bits10a1 << 1);
        uint imediato = EstenderSinal(imediato21, 21);

        Operacao operacao = _decodificador.IdentificarOperacaoJ(opcode);
        ValidarOperacao(operacao, FormatoInstrucao.J);

        _banco.Escrever((int)rd, proximoPc);
        return ("JAL", unchecked(enderecoAtual + imediato));
    }

    private string ExecutarFormatoCustom(uint instrucao, uint opcode)
    {
        uint rd = (instrucao >> 7) & 0x1Fu;
        uint funct3 = (instrucao >> 12) & 0x7u;
        uint rs1 = (instrucao >> 15) & 0x1Fu;
        uint rs2 = (instrucao >> 20) & 0x1Fu;
        uint funct7 = (instrucao >> 25) & 0x7Fu;

        Operacao operacao = _decodificador.IdentificarOperacaoCustom(opcode);
        if (operacao != Operacao.Bswap || funct3 != 0 || rs2 != 0 || funct7 != 0)
            throw new InvalidOperationException("Instrução customizada BSWAP inválida.");

        uint resultado = _ula.Executar(operacao, _banco.Ler((int)rs1), 0);
        _banco.Escrever((int)rd, resultado);
        return "BSWAP";
    }

    private static uint EstenderSinal(uint valor, int quantidadeBits)
    {
        uint mascara = (1u << quantidadeBits) - 1u;
        uint bitSinal = 1u << (quantidadeBits - 1);
        valor &= mascara;
        return (valor & bitSinal) != 0 ? valor | ~mascara : valor;
    }

    private static void ValidarOperacao(Operacao operacao, FormatoInstrucao formato)
    {
        if (operacao == Operacao.NaoReconhecida)
            throw new InvalidOperationException($"Operação {formato} não reconhecida.");
    }

    private void Registrar(string mensagem) => Log?.Invoke(mensagem);
}
