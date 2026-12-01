namespace SimuladorRiscV;

internal static class ProgramaDemonstracao
{
    public const uint EnderecoRotinaInterrupcao = 0x1000u;
    public const uint EnderecoDadosRam = 0x2000u;
    public const uint EnderecoBaseVram = 0x80000u;

    public static uint[] CriarPrograma()
    {
        var programa = new List<uint>();

        // Inicialização e instrução especial do Grupo 2.
        programa.Add(CodificadorRiscV.U(0x12345u, 1, 0x37u));       // LUI x1, 0x12345
        programa.Add(CodificadorRiscV.I(0x678, 1, 0, 1));          // ADDI x1, x1, 0x678
        programa.Add(CodificadorRiscV.Bswap(2, 1));                // BSWAP x2, x1
        programa.Add(CodificadorRiscV.I(2, 0, 0, 6));               // ADDI x6, x0, 2
        programa.Add(CodificadorRiscV.I(-1, 0, 0, 14));             // ADDI x14, x0, -1

        // Todas as operações obrigatórias do formato R.
        programa.Add(CodificadorRiscV.R(0x00, 2, 1, 0, 3));        // ADD x3, x1, x2
        programa.Add(CodificadorRiscV.R(0x20, 2, 1, 0, 4));        // SUB x4, x1, x2
        programa.Add(CodificadorRiscV.R(0x00, 6, 1, 1, 5));        // SLL x5, x1, x6
        programa.Add(CodificadorRiscV.R(0x00, 1, 14, 2, 7));       // SLT x7, x14, x1 (x14 será -1)
        programa.Add(CodificadorRiscV.R(0x00, 1, 14, 3, 8));       // SLTU x8, x14, x1
        programa.Add(CodificadorRiscV.R(0x00, 2, 1, 4, 9));        // XOR x9, x1, x2
        programa.Add(CodificadorRiscV.R(0x00, 6, 2, 5, 10));       // SRL x10, x2, x6
        programa.Add(CodificadorRiscV.R(0x20, 6, 14, 5, 11));      // SRA x11, x14, x6
        programa.Add(CodificadorRiscV.R(0x00, 2, 1, 6, 12));       // OR x12, x1, x2
        programa.Add(CodificadorRiscV.R(0x00, 2, 1, 7, 13));       // AND x13, x1, x2

        // Instruções imediatas.
        programa.Add(CodificadorRiscV.I(1, 14, 2, 15));            // SLTI x15, x14, 1
        programa.Add(CodificadorRiscV.I(1, 14, 3, 16));            // SLTIU x16, x14, 1
        programa.Add(CodificadorRiscV.I(0x55, 1, 4, 17));          // XORI x17, x1, 0x55
        programa.Add(CodificadorRiscV.I(0x100, 0, 6, 18));         // ORI x18, x0, 0x100
        programa.Add(CodificadorRiscV.I(0x0FF, 1, 7, 19));         // ANDI x19, x1, 0xFF
        programa.Add(CodificadorRiscV.I(4, 1, 1, 20));             // SLLI x20, x1, 4
        programa.Add(CodificadorRiscV.I(4, 1, 5, 21));             // SRLI x21, x1, 4
        programa.Add(CodificadorRiscV.I(0x404, 14, 5, 22));        // SRAI x22, x14, 4

        // Carrega uma mensagem ASCII na VRAM usando SW.
        programa.Add(CodificadorRiscV.U(0x80u, 30, 0x37u));        // LUI x30, 0x80 -> 0x80000
        CodificadorRiscV.AdicionarConstante(programa, 29, 0x43534952u); // "RISC"
        programa.Add(CodificadorRiscV.S(0, 29, 30, 2));            // SW x29, 0(x30)
        CodificadorRiscV.AdicionarConstante(programa, 29, 0x4F20562Du); // "-V O"
        programa.Add(CodificadorRiscV.S(4, 29, 30, 2));            // SW x29, 4(x30)
        CodificadorRiscV.AdicionarConstante(programa, 29, 0x000A214Bu); // "K!\n\0"
        programa.Add(CodificadorRiscV.S(8, 29, 30, 2));            // SW x29, 8(x30)

        // Teste de armazenamento e leitura na RAM principal.
        programa.Add(CodificadorRiscV.U(0x2u, 23, 0x37u));         // LUI x23, 0x2 -> 0x2000
        programa.Add(CodificadorRiscV.S(0, 1, 23, 2));             // SW x1, 0(x23)
        programa.Add(CodificadorRiscV.I(0, 23, 2, 24, 0x03u));      // LW x24, 0(x23)

        // Teste das seis condições de desvio. Cada desvio salta uma ADDI.
        programa.Add(CodificadorRiscV.B(8, 1, 1, 0));               // BEQ x1, x1, +8
        programa.Add(CodificadorRiscV.I(111, 0, 0, 28));            // Deve ser ignorada
        programa.Add(CodificadorRiscV.B(8, 2, 1, 1));               // BNE x1, x2, +8
        programa.Add(CodificadorRiscV.I(112, 0, 0, 28));            // Deve ser ignorada
        programa.Add(CodificadorRiscV.B(8, 1, 14, 4));              // BLT x14, x1, +8
        programa.Add(CodificadorRiscV.I(113, 0, 0, 28));            // Deve ser ignorada
        programa.Add(CodificadorRiscV.B(8, 14, 1, 5));              // BGE x1, x14, +8
        programa.Add(CodificadorRiscV.I(114, 0, 0, 28));            // Deve ser ignorada
        programa.Add(CodificadorRiscV.B(8, 2, 1, 6));               // BLTU x1, x2, +8
        programa.Add(CodificadorRiscV.I(115, 0, 0, 28));            // Deve ser ignorada
        programa.Add(CodificadorRiscV.B(8, 1, 2, 7));               // BGEU x2, x1, +8
        programa.Add(CodificadorRiscV.I(116, 0, 0, 28));            // Deve ser ignorada

        // Instruções adicionais U e J; x25 começa em zero no banco de registradores.
        programa.Add(CodificadorRiscV.U(1u, 27, 0x17u));            // AUIPC x27, 1
        programa.Add(CodificadorRiscV.J(8, 0));                     // JAL x0, +8
        programa.Add(CodificadorRiscV.I(123, 0, 0, 28));            // Deve ser ignorada

        return programa.ToArray();
    }

    public static uint[] CriarRotinaInterrupcao()
    {
        return
        [
            CodificadorRiscV.S(0x300, 2, 0, 2),                     // SW x2, 0x300(x0) - salva registrador usado pelo programa
            CodificadorRiscV.S(0x304, 26, 0, 2),                    // SW x26, 0x304(x0)
            CodificadorRiscV.S(0x308, 29, 0, 2),                    // SW x29, 0x308(x0)
            CodificadorRiscV.I(1, 25, 0, 25),                       // ADDI x25, x25, 1 - contador de interrupções
            CodificadorRiscV.U(0x2u, 26, 0x37u),                    // LUI x26, 0x2 -> RAM 0x2000
            CodificadorRiscV.I(73, 0, 0, 29),                       // ADDI x29, x0, 'I'
            CodificadorRiscV.S(4, 29, 26, 2),                       // SW x29, 4(x26)
            CodificadorRiscV.I(0x308, 0, 2, 29, 0x03u),              // LW x29, 0x308(x0) - restaura
            CodificadorRiscV.I(0x304, 0, 2, 26, 0x03u),              // LW x26, 0x304(x0) - restaura
            CodificadorRiscV.I(0x300, 0, 2, 2, 0x03u),                // LW x2, 0x300(x0) - restaura
            CodificadorRiscV.I(0, 31, 0, 0, 0x67u)                   // JALR x0, x31, 0 - retorno ao programa principal
        ];
    }
}
