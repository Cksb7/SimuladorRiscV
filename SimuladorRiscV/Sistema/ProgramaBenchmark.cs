using System.Globalization;
using System.Text.RegularExpressions;

namespace SimuladorRiscV;

internal static class ProgramaBenchmark
{
    public const int RepeticoesPadrao = 80;

    // Carga didática determinística com dependências, acessos à RAM e load-use.
    // A mesma sequência é executada pelas duas microarquiteturas.
    public static uint[] Criar(int repeticoes = RepeticoesPadrao)
    {
        if (repeticoes < 1 || repeticoes > 200)
            throw new ArgumentOutOfRangeException(nameof(repeticoes), "Use entre 1 e 200 repetições para manter o código antes da área de dados em 0x2000.");

        var programa = new List<uint>
        {
            CodificadorRiscV.I(0, 0, 0, 1),          // ADDI x1, x0, 0
            CodificadorRiscV.I(0, 0, 0, 2),          // ADDI x2, x0, 0
            CodificadorRiscV.U(2, 10, 0x37u),        // LUI x10, 2 -> endereço 0x2000
            CodificadorRiscV.I(1, 0, 0, 9),          // ADDI x9, x0, 1
            CodificadorRiscV.I(1, 0, 0, 12)          // ADDI x12, x0, 1
        };

        for (int indice = 0; indice < repeticoes; indice++)
        {
            programa.Add(CodificadorRiscV.I(1, 1, 0, 1));        // ADDI x1, x1, 1
            programa.Add(CodificadorRiscV.R(0, 1, 2, 0, 2));    // ADD x2, x2, x1
            programa.Add(CodificadorRiscV.R(0, 2, 3, 4, 3));    // XOR x3, x3, x2
            programa.Add(CodificadorRiscV.S(0, 2, 10, 2));      // SW x2, 0(x10)
            programa.Add(CodificadorRiscV.I(0, 10, 2, 4, 0x03u)); // LW x4, 0(x10)
            programa.Add(CodificadorRiscV.R(0, 3, 4, 0, 5));    // ADD x5, x4, x3
            programa.Add(CodificadorRiscV.R(0, 2, 5, 6, 6));    // OR x6, x5, x2
            programa.Add(CodificadorRiscV.R(0, 1, 6, 7, 7));    // AND x7, x6, x1
            programa.Add(CodificadorRiscV.R(0, 9, 7, 5, 8));    // SRL x8, x7, x9
            programa.Add(CodificadorRiscV.R(0x20, 12, 8, 5, 11)); // SRA x11, x8, x12
        }

        programa.Add(CodificadorRiscV.S(4, 11, 10, 2));         // SW x11, 4(x10)
        return programa.ToArray();
    }

    // Formato aceito para benchmark externo: uma palavra de máquina hexadecimal
    // por linha. Também aceita linhas com endereço + palavra, usando o último campo.
    public static uint[] LerArquivoHexadecimal(string caminho)
    {
        if (!File.Exists(caminho))
            throw new FileNotFoundException("Arquivo de benchmark não encontrado.", caminho);

        var instrucoes = new List<uint>();
        foreach (string linhaOriginal in File.ReadLines(caminho))
        {
            string linha = linhaOriginal.Split('#', ';')[0].Trim();
            if (linha.Length == 0)
                continue;

            MatchCollection correspondencias = Regex.Matches(
                linha,
                @"(?i)(?:0x)?[0-9a-f]{8}");

            if (correspondencias.Count == 0)
                continue;

            string token = correspondencias[correspondencias.Count - 1].Value;
            if (token.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                token = token[2..];

            if (!uint.TryParse(token, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint palavra))
                throw new FormatException($"Palavra hexadecimal inválida na linha: {linhaOriginal}");

            instrucoes.Add(palavra);
        }

        if (instrucoes.Count == 0)
            throw new InvalidDataException("O arquivo não contém palavras de instrução de 32 bits reconhecíveis.");

        return instrucoes.ToArray();
    }
}
