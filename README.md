# Fibonacci in gforth

Two GNU Forth (gforth) programs over a shared arbitrary-precision library:
`fibi` prints the first N Fibonacci numbers, and `fastfib.fs` prints just
F(N) by fast doubling. Everything here is Forth for gforth: each program
starts with a shebang that runs gforth, and every example below is either
`./program N` (the shebang execs gforth) or `gforth program N`.

## Requirements

- gforth. Written and tested with gforth 0.7.3 (Homebrew, macOS):

  ```sh
  brew install gforth
  ```

- The shebang line is `#! /opt/homebrew/bin/gforth`. If gforth lives
  elsewhere, change that line or run the programs through the interpreter, as
  in the `gforth script N` examples.

The two programs and `bignum-test.fs` are executable (`chmod +x` is already
applied in the repository).

## Usage

`fibi N` prints F(0) through F(N-1):

```sh
$ ./fibi 10
0 1 1 2 3 5 8 13 21 34
```

The same works as `gforth fibi 10`. `0` prints an empty line; `1` prints
`0`.

`fastfib.fs N` prints a single value, F(N):

```sh
$ ./fastfib.fs 100
354224848179261915075
```

## Command line behavior

| Input | Result |
|---|---|
| `./fibi 10` | ten terms, exit 0 |
| `./fibi` | `usage: fibi N` on stderr, exit 2 |
| `./fibi xyz` | `fibi: N must be a non-negative integer`, exit 2 |
| `./fibi -3` | same error, exit 2 |

`./fastfib.fs` follows the same rules, with `usage: fastfib N` and
`fastfib: N must be a non-negative integer`.

`N` is parsed with gforth's `s>number?`, which follows Forth number syntax. A
`.` inside a number is the double-cell marker, so `3.5` is read as 35. Use
plain decimal integers.

## Design

Both programs are thin clients of `bignum.fs`: value layout, limb arithmetic
(add, subtract, compare, multiply, shift), division (by a cell and full
long division), gcd, decimal printing, and decimal parsing (`s>bn`) live
there once. Each call allocates its value blocks on the heap and frees them
on return, so a call cannot disturb another; nothing lives in globals except
the Karatsuba threshold and the print table.

`bignum.fs` stores numbers as little-endian base 10^9 limbs after a two-cell
header (`len`, `cap`). Base 10^9 is the compromise that makes both ends cheap:

- Printing pays a division loop for the top limb only, then three table
  lookups per interior limb.
- The product of two limbs, `(10^9-1)^2`, fits a 64-bit cell, so schoolbook
  multiplication needs no double-cell product handling beyond that.

`fibi` is the iterative add loop: it keeps two values and prints each one.
`fastfib.fs` walks N's bits from the top with fast doubling:

```text
F(2k)   = F(k) * (2F(k+1) - F(k))
F(2k+1) = F(k)^2 + F(k+1)^2
```

so it performs O(log N) big multiplications instead of O(N) big additions.
Measured with `gforth` 0.7.3 on the machine these were written on:

| N | `fibi` (first N terms) | `fastfib` (F(N) only) |
|---|---|---|
| 10,000 | 0.11 s | 0.011 s |
| 20,000 | 0.43 s | 0.014 s |
| 40,000 | 1.7 s | 0.028 s |
| 1,000,000 | — | 3.4 s |

At N = 40,000 the last printed term, F(39999), has 8,359 digits; F(1,000,000)
has 208,988.

## Multiplication

`bn-mul` uses schoolbook multiplication below 32 limbs and Karatsuba above
(`bn-kara-threshold`). The measured crossover is around 40 limbs, about 360
decimal digits; below that the split costs more than it saves. With
`gforth` 0.7.3 on the same machine, one multiplication of two N-limb values:

| limbs | schoolbook | Karatsuba |
|---|---|---|
| 1,024 | 47.5 ms | 15.4 ms |
| 2,048 | 191.6 ms | 45.3 ms |

The result block must be distinct from the operands and have room for
`len a + len b` limbs. `bignum-test.fs` checks 100! against its known decimal
and checks Karatsuba against schoolbook on pseudo-random operands at several
sizes and imbalances.

## Tests

`bignum-test.fs` asserts formatting (zero, limb boundaries, zero-padded
interior limbs), carries, borrows, comparisons, multiplication, operand
aliasing, decimal parsing, shifts, division by a cell, full division (known
values, `a < b`, `a = b`, multi-limb divisors, and `a = q*b + r`, `r < b` on
pseudo-random operands), gcd, and F(100):

```sh
gforth bignum-test.fs
```

It prints `77 checks ok` and exits 0, or reports each failing check and
exits 1.

## License

MIT. See [LICENSE](LICENSE). Use, copy, modify and redistribute freely; keep
the copyright notice. No other condition.

## How the shebang works

gforth defines `#!` as an immediate word that posts `\`:
`POSTPONE \ ; immediate`. So the first line is both a Unix shebang and a Forth
comment, and a file can be a shell executable and a valid gforth program at
once. The space after `#!` matters: without it the first token is
`#!/opt/homebrew/bin/gforth`, and gforth reports an undefined word.
