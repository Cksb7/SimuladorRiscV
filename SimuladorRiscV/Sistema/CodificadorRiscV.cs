namespace SimuladorRiscV;

// Pequenos codificadores usados para montar o programa didático de demonstração.
internal static class CodificadorRiscV
{
    public static uint R(int funct7, int rs2, int rs1, int funct3, int rd)
    {
        return ((uint)(funct7 & 0x7F) << 25)
            | ((uint)(rs2 & 0x1F) << 20)
            | ((uint)(rs1 & 0x1F) << 15)
            | ((uint)(funct3 & 0x7) << 12)
            | ((uint)(rd & 0x1F) << 7)
            | 0x33u;
    }

    public static uint I(int imediato, int rs1, int funct3, int rd, uint opcode = 0x13u)
    {
        uint imm = unchecked((uint)imediato) & 0xFFFu;
        return (imm << 20)
            | ((uint)(rs1 & 0x1F) << 15)
            | ((uint)(funct3 & 0x7) << 12)
            | ((uint)(rd & 0x1F) << 7)
            | (opcode & 0x7Fu);
    }

    public static uint S(int imediato, int rs2, int rs1, int funct3)
    {
        uint imm = unchecked((uint)imediato) & 0xFFFu;
        uint parteAlta = (imm >> 5) & 0x7Fu;
        uint parteBaixa = imm & 0x1Fu;

        return (parteAlta << 25)
            | ((uint)(rs2 & 0x1F) << 20)
            | ((uint)(rs1 & 0x1F) << 15)
            | ((uint)(funct3 & 0x7) << 12)
            | (parteBaixa << 7)
            | 0x23u;
    }

    public static uint B(int imediato, int rs2, int rs1, int funct3)
    {
        uint imm = unchecked((uint)imediato) & 0x1FFFu;

        uint bit12 = (imm >> 12) & 0x1u;
        uint bits10a5 = (imm >> 5) & 0x3Fu;
        uint bits4a1 = (imm >> 1) & 0xFu;
        uint bit11 = (imm >> 11) & 0x1u;

        return (bit12 << 31)
            | (bits10a5 << 25)
            | ((uint)(rs2 & 0x1F) << 20)
            | ((uint)(rs1 & 0x1F) << 15)
            | ((uint)(funct3 & 0x7) << 12)
            | (bits4a1 << 8)
            | (bit11 << 7)
            | 0x63u;
    }

    public static uint U(uint imediato20, int rd, uint opcode)
    {
        return ((imediato20 & 0xFFFFFu) << 12)
            | ((uint)(rd & 0x1F) << 7)
            | (opcode & 0x7Fu);
    }

    public static uint J(int imediato, int rd)
    {
        uint imm = unchecked((uint)imediato) & 0x1FFFFFu;
        uint bit20 = (imm >> 20) & 0x1u;
        uint bits10a1 = (imm >> 1) & 0x3FFu;
        uint bit11 = (imm >> 11) & 0x1u;
        uint bits19a12 = (imm >> 12) & 0xFFu;

        return (bit20 << 31)
            | (bits10a1 << 21)
            | (bit11 << 20)
            | (bits19a12 << 12)
            | ((uint)(rd & 0x1F) << 7)
            | 0x6Fu;
    }

    public static uint Bswap(int rd, int rs1)
    {
        return ((uint)(rs1 & 0x1F) << 15)
            | ((uint)(rd & 0x1F) << 7)
            | 0x0Bu;
    }

    public static void AdicionarConstante(List<uint> programa, int rd, uint valor)
    {
        long valorComSinal = valor;
        long imediatoBaixo = valor & 0xFFFu;

        if (imediatoBaixo >= 0x800)
            imediatoBaixo -= 0x1000;

        long imediatoAlto = (valorComSinal - imediatoBaixo) >> 12;
        programa.Add(U(unchecked((uint)imediatoAlto), rd, 0x37u));

        if (imediatoBaixo != 0)
            programa.Add(I((int)imediatoBaixo, rd, 0, rd));
    }
}
