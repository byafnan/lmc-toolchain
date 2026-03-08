# lmc-toolchain

[![tests](https://github.com/afnanamirruddin/lmc-toolchain/actions/workflows/tests.yml/badge.svg)](https://github.com/afnanamirruddin/lmc-toolchain/actions/workflows/tests.yml)

An assembler and emulator for the Little Man Computer (LMC), a teaching model of a CPU with 100 mailboxes and one accumulator.
It turns `.lmc` source into mailbox codes, runs them, and can print every fetch-decode-execute cycle so you can follow the machine step by step.

```
$ lmc run samples/sort3.lmc 3 9 4
9
4
3
```

## How to run

Needs the .NET 10 SDK.

```
dotnet run --project src/Lmc.Cli -- assemble samples/max3.lmc        # print mailbox codes
dotnet run --project src/Lmc.Cli -- run samples/max3.lmc 3 9 4       # print outputs
dotnet run --project src/Lmc.Cli -- trace samples/max3.lmc 3 9 4     # print every cycle
```

Inputs come after the file name, one number (0-999) each. Errors print as `error: line 4: undefined label 'loop'` and exit with code 1.

Sample programs in `samples/`:

| File | What it does |
|---|---|
| `add.lmc` | adds two inputs |
| `subtract.lmc` | first input minus second |
| `max3.lmc` | largest of three inputs |
| `sort3.lmc` | three inputs, largest to smallest |
| `odds.lmc` | odd numbers 1 to 99 |
| `squares.lmc` | running sums of 1, 3, ..., 39, which are 1, 4, 9, ..., 400 |

## How to test

```
dotnet test
```

## Instruction set

| Mnemonic | Code | Effect |
|---|---|---|
| `ADD xx` | 1xx | ACC = (ACC + mailbox xx) mod 1000, flag cleared |
| `SUB xx` | 2xx | r = ACC - mailbox xx; flag = r < 0; ACC = r mod 1000 |
| `STA xx` | 3xx | mailbox xx = ACC |
| `LDA xx` | 5xx | ACC = mailbox xx, flag cleared |
| `BRA xx` | 6xx | jump to xx |
| `BRZ xx` | 7xx | jump to xx if ACC is 0 and the flag is clear |
| `BRP xx` | 8xx | jump to xx if the flag is clear |
| `INP` | 901 | ACC = next input, flag cleared |
| `OUT` | 902 | append ACC to the output |
| `HLT` / `COB` | 000 | stop |
| `DAT [v]` | v | a data mailbox holding v (default 0) |

Source format: `[label] MNEMONIC [operand]`, one per line. Mnemonics are case-insensitive. Operands are a number or a label. Comments start with `//` or `;`.

Any other code (for example 403 or 903) stops the machine with an error. So does running out of input, and so does going past 10000 cycles.

## Fetch-decode-execute

Each cycle the machine:

1. **Fetch**: copies the mailbox at PC into IR and adds 1 to PC.
2. **Decode**: the first digit of IR picks the operation, the last two digits are the address.
3. **Execute**: does the operation. A branch writes a new value into PC.

Real output of `lmc trace samples/max3.lmc 3 9 4` (the registers are shown after the cycle, `neg` is the negative flag):

```
cycle  PC  IR   op   ACC  neg  action
    1  00  901  INP  003    0  ACC = input 3
    2  01  320  STA  003    0  mailbox 20 = 3
    3  02  901  INP  009    0  ACC = input 9
    4  03  321  STA  009    0  mailbox 21 = 9
    5  04  901  INP  004    0  ACC = input 4
    6  05  322  STA  004    0  mailbox 22 = 4
    7  06  520  LDA  003    0  ACC = mailbox 20 (3)
    8  07  221  SUB  994    1  ACC = 3 - mailbox 21 (9) = -6
    9  08  811  BRP  994    1  flag set, no jump
   10  09  521  LDA  009    0  ACC = mailbox 21 (9)
   11  10  320  STA  009    0  mailbox 20 = 9
   12  11  520  LDA  009    0  ACC = mailbox 20 (9)
   13  12  222  SUB  005    0  ACC = 9 - mailbox 22 (4) = 5
   14  13  817  BRP  005    0  flag clear, jump to 17
   15  17  520  LDA  009    0  ACC = mailbox 20 (9)
   16  18  902  OUT  009    0  output 9
   17  19  000  HLT  009    0  halt
output: 9
```

Cycle 8 shows why the flag exists: 3 - 9 is -6, the accumulator can only hold 0-999, so it keeps 994 and sets the flag. BRP then reads the flag, not the 994.

## How it works

- `src/Lmc.Core/Assembler.cs`: pass 1 gives each line a mailbox and records labels; pass 2 encodes each line, so a label can be used before it is defined.
- `src/Lmc.Core/Machine.cs`: the emulator. `Step()` runs one cycle and returns what it did; `Run()` steps until HLT.
- `src/Lmc.Cli/Program.cs`: the `lmc` command.

## Limitations

- No negative numbers in `DAT`; labels are case-sensitive.
- A negative subtraction result is shown as 1000 + result (for example -6 prints as 994).
- No GUI, macros or interactive mode.

## License

© Afnan Amirruddin. All rights reserved. Shared for viewing and learning.
