# Simulador RISC-V

Simulador de uma CPU baseada no subconjunto de 32 bits da arquitetura RISC-V (RV32I), desenvolvido em grupo com C# e .NET 10.

O projeto permite acompanhar o funcionamento de um processador, desde a busca e decodificação das instruções até sua execução, escrita de resultados e acesso à memória. Também conta com recursos adicionais para explorar diferentes formas de execução e organização de um computador.

## Funcionalidades

- **CPU:** banco de 32 registradores, contador de programa (PC), decodificador e ULA.
- **Instruções:** suporte aos formatos R, I, S, B, U e J.
- **BSWAP:** instrução personalizada que inverte a ordem dos quatro bytes de uma palavra de 32 bits.
- **Memória:** RAM, VRAM e mapa de endereçamento com validação de limites e alinhamento.
- **Barramento:** comunicação entre processador, memória e periféricos.
- **Cache e MMU:** cache de 256 linhas, organizada em 64 conjuntos de 4 vias, com blocos de 4 palavras e política de substituição LRU.
- **Pipeline:** execução em cinco estágios, com encaminhamento de resultados e tratamento de dependências e desvios.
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

A cache utiliza associação por conjunto, com política LRU. As operações de escrita utilizam *write-through* e *write-allocate*. Os acessos à região de periféricos não passam pela cache.

## Modos de execução

O simulador possui duas formas de execução:

### Ciclo único

Cada instrução percorre as etapas de busca, decodificação, execução, acesso à memória e escrita do resultado em um único ciclo da arquitetura.

### Pipeline

A execução é dividida em cinco estágios:

- **IF:** busca da instrução.
- **ID:** decodificação.
- **EX:** execução.
- **MEM:** acesso à memória.
- **WB:** escrita do resultado.

O pipeline implementa encaminhamento de resultados (*forwarding*), inserção de bolha para dependências do tipo *load-use* e descarte de instruções do caminho sequencial quando um desvio ou salto é tomado.

## Interface gráfica

A interface foi desenvolvida em Windows Forms e permite acompanhar o estado do processador durante a execução.

Entre os recursos disponíveis:

- Visualização dos registradores e do PC.
- Acompanhamento das instruções executadas.
- Consulta e edição da RAM e VRAM.
- Visualização da cache e da MMU.
- Acompanhamento dos estágios do pipeline.
- Histórico de eventos e operações do barramento.
- Visualização da saída ASCII da VRAM.
- Execução, pausa, reinicialização e avanço passo a passo.

## Interrupções

O simulador permite solicitar uma interrupção externa por meio do teclado ou da interface gráfica.

A rotina de tratamento é carregada na memória e executada quando a interrupção é reconhecida. O endereço de retorno é preservado para que a CPU possa retomar a execução do programa principal após o atendimento.

## Benchmark

O simulador possui uma ferramenta para comparar os modos de ciclo único e pipeline utilizando a mesma sequência de instruções.

São apresentados dados como:

- Quantidade de instruções executadas.
- Número de ciclos e CPI.
- Acertos, falhas e substituições da cache.
- Bolhas por dependência.
- Encaminhamentos de resultados.
- Desvios tomados e instruções descartadas.
- Taxa de acerto da cache.
- Tempo arquitetural estimado e tempo de simulação em software.

O tempo arquitetural é calculado com base no número de ciclos e em períodos de clock definidos por um modelo didático. Não representa uma medição física de um processador real.

## Tecnologias utilizadas

- C#
- .NET 10
- Windows Forms
- Visual Studio
- Git e GitHub

## Como executar

### Requisitos

- Windows.
- .NET 10 SDK.
- Visual Studio 2026 (versão 18.0 ou superior), caso prefira utilizar o ambiente de desenvolvimento.

Clone o repositório:

```bash
git clone https://github.com/Cksb7/SimuladorRiscV.git
```

Entre na pasta do projeto:

```bash
cd SimuladorRiscV
```

### Execução em ciclo único

```bash
dotnet run --project SimuladorRiscV/SimuladorRiscV.csproj
```

### Execução em pipeline

```bash
dotnet run --project SimuladorRiscV/SimuladorRiscV.csproj -- --pipeline
```

### Pipeline com interrupção automática

```bash
dotnet run --project SimuladorRiscV/SimuladorRiscV.csproj -- --pipeline --auto-interrupt
```

### Interface gráfica

```bash
dotnet run --project SimuladorRiscV/SimuladorRiscV.csproj -- --gui
```

### Benchmark

```bash
dotnet run --project SimuladorRiscV/SimuladorRiscV.csproj -- --benchmark
```

### Compilação

Para compilar o projeto sem iniciar a execução:

```bash
dotnet build SimuladorRiscV/SimuladorRiscV.csproj
```
