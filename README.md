# Simulador RISC-V

Simulador de uma CPU baseada no subconjunto de 32 bits da arquitetura RISC-V (RV32I), desenvolvido em grupo com C# e .NET 10.

O projeto permite acompanhar o funcionamento de um processador, desde a busca e decodificação das instruções até sua execução, escrita de resultados e acesso à memória. Também conta com recursos adicionais para explorar diferentes formas de execução e organização de um computador.

## Funcionalidades

- **CPU:** banco de 32 registradores, contador de programa (PC), decodificador e ULA.
- **Instruções:** suporte aos formatos R, I, S, B, U e J.
- **BSWAP:** instrução personalizada que inverte a ordem dos quatro bytes de uma palavra de 32 bits.
- **Memória:** RAM, VRAM e mapa de endereçamento com validação de limites e alinhamento.
- **Barramento:** comunicação entre processador, memória e periféricos.
- **Cache e MMU:** cache de 256 linhas, associativa por conjunto, com política de substituição LRU.
- **Pipeline:** execução em cinco estágios, com tratamento de dependências e desvios.
- **Interrupções:** acionamento externo pelo teclado e execução de rotina de tratamento.
- **Interface gráfica:** visualização dos componentes e interação com o simulador.
- **Benchmark:** comparação entre os modos de ciclo único e pipeline.

## Instruções suportadas

| Formato | Instruções |
|---|---|
| R | ADD, SUB, SLL, SLT, SLTU, XOR, SRL, SRA, OR, AND |
| I | ADDI, SLTI, SLTIU, XORI, ORI, ANDI, SLLI, SRLI, SRAI, LW, JALR |
| S | SW |
| B | BEQ, BNE, BLT, BGE, BLTU, BGEU |
| U | LUI, AUIPC |
| J | JAL |
| Personalizada | BSWAP |

O simulador implementa um subconjunto da arquitetura RV32I, além da instrução personalizada BSWAP. Não contempla todos os recursos da especificação RISC-V.

## Memória

O mapa de memória está organizado da seguinte forma:

| Região | Endereço inicial | Endereço final | Capacidade |
|---|---|---|---|
| RAM | `0x00000` | `0x7FFFF` | 512 KiB |
| VRAM | `0x80000` | `0x8FFFF` | 64 KiB |
| Reservada | `0x90000` | `0x9FBFF` | 63 KiB |
| Periféricos (MMIO) | `0x9FC00` | `0x9FFFF` | 1 KiB |

A memória trabalha com palavras de 32 bits e armazenamento little-endian.

Também são realizadas verificações de alinhamento, limites de endereçamento e acesso às regiões reservadas.

## Modos de execução

O simulador possui duas formas de execução:

**Ciclo único**

Cada instrução percorre as etapas de busca, decodificação, execução, acesso à memória e escrita do resultado em um único ciclo da arquitetura.

**Pipeline**

A execução é dividida em cinco estágios:

- IF — Busca da instrução.
- ID — Decodificação.
- EX — Execução.
- MEM — Acesso à memória.
- WB — Escrita do resultado.

O pipeline também implementa encaminhamento de resultados (*forwarding*), tratamento de dependências e descarte de instruções após desvios e saltos tomados.

## Interface gráfica

A interface foi desenvolvida em Windows Forms e permite acompanhar o estado do processador durante a execução.

Entre os recursos disponíveis:

- Visualização dos registradores e do PC.
- Acompanhamento das instruções.
- Consulta e edição da RAM e VRAM.
- Visualização da cache e da MMU.
- Acompanhamento dos estágios do pipeline.
- Histórico de eventos e operações do barramento.
- Visualização da saída ASCII.
- Execução, pausa, reinicialização e avanço passo a passo.

## Benchmark

O simulador possui uma ferramenta para comparar os modos de ciclo único e pipeline.

São apresentados dados como quantidade de instruções executadas, ciclos, CPI, acertos e falhas de cache e tempos de execução.

O tempo arquitetural apresentado é uma estimativa baseada no modelo de clock configurado, não uma medição física de um processador real.

## Tecnologias utilizadas

- C#
- .NET 10
- Windows Forms
- Visual Studio
- Git e GitHub

## Como executar

**Requisitos:**
- Windows 10 ou 11.
- .NET 10 SDK.
- Visual Studio 2022 (opcional, recomendado para trabalhar com o projeto).

Clone o repositório:

```bash
git clone https://github.com/Cksb7/SimuladorRiscV.git
```

Entre na pasta:

```bash
cd SimuladorRiscV
```

Execute no modo ciclo único:

```bash
dotnet run --project SimuladorRiscV/SimuladorRiscV.csproj
```

Para executar em pipeline:

```bash
dotnet run --project SimuladorRiscV/SimuladorRiscV.csproj -- --pipeline
```

Para abrir a interface gráfica:

```bash
dotnet run --project SimuladorRiscV/SimuladorRiscV.csproj -- --gui
```

Para executar o benchmark:

```bash
dotnet run --project SimuladorRiscV/SimuladorRiscV.csproj -- --benchmark
```
