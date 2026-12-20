# Big-number demos in gforth

Ten GNU Forth (gforth) programs over a shared arbitrary-precision
library: `fib.fs` prints the first N Fibonacci numbers, `fastfib.fs` prints
just F(N) by fast doubling, `factorial.fs` prints N!, `primes.fs` prints
every prime up to N, `pi.fs` prints pi to N decimal places, `isprime.fs`
tests a decimal integer of any size for primality, `factor.fs` prints the
prime factorization of a decimal integer, `rsa.fs` generates an RSA key and
round-trips a message, `ecm.fs` looks for a factor with Lenstra's
elliptic-curve method, and `pollard-p-1.fs` finds factors when p-1 is smooth.
Everything here is Forth for gforth: each program starts with a shebang that
runs gforth, and every example below is either `./program N` (the shebang
execs gforth) or `gforth program N`.

## Requirements

- gforth. Written and tested with gforth 0.7.3 (Homebrew, macOS):

  ```sh
  brew install gforth
  ```

- The shebang line is `#! /opt/homebrew/bin/gforth`. If gforth lives
  elsewhere, change that line or run the programs through the interpreter, as
  in the `gforth script N` examples.

The nine programs and `bignum-test.fs` are executable (`chmod +x` is already
applied in the repository).

## Usage

`fib.fs N` prints F(0) through F(N-1):

```sh
$ ./fib.fs 10
0 1 1 2 3 5 8 13 21 34
```

The same works as `gforth fib.fs 10`. `0` prints an empty line; `1` prints
`0`.

`fastfib.fs N` prints a single value, F(N):

```sh
$ ./fastfib.fs 100
354224848179261915075
```

`factorial.fs N` prints N!. Both `0!` and `1!` print `1`:

```sh
$ ./factorial.fs 20
2432902008176640000
```

`primes.fs N` prints every prime up to N on one line, space-separated:

```sh
$ ./primes.fs 30
2 3 5 7 11 13 17 19 23 29
```

`pi.fs N` prints pi to N decimal places, truncated:

```sh
$ ./pi.fs 50
3.14159265358979323846264338327950288419716939937510
```

`isprime.fs N` prints `prime` or `composite` for a decimal integer of any
size:

```sh
$ ./isprime.fs 170141183460469231731687303715884105727
prime
$ ./isprime.fs 147573952589676412927
composite
```

`factor.fs N` prints the prime factorization of N, for N >= 2:

```sh
$ ./factor.fs 360
360 = 2^3 * 3^2 * 5
$ ./factor.fs 147573952589676412927
147573952589676412927 = 193707721 * 761838257287
```

`rsa.fs BITS MESSAGE` generates a key of about BITS bits, encrypts MESSAGE
with e = 65537 and decrypts it again (demo only: no padding, and the private
exponent is printed):

```sh
$ ./rsa.fs 64 12345
bits = 64
e = 65537
n = <random 20-digit modulus>
d = <private exponent>
message = 12345
ciphertext = <...>
decrypted = 12345
ok
```

`ecm.fs N [B1 B2 CURVES]` searches for a factor with ECM (stage 1 and 2);
defaults are B1 = 2000, B2 = 20000, 20 curves, and it prints `none` when
the bounds are too small:

```sh
$ ./ecm.fs 1000036000099 100 5000 40
1000033
```

`pollard-p-1.fs N [B1]` finds a factor when N has a prime factor p where
p-1 is B1-smooth (all prime factors of p-1 are <= B1). The algorithm computes
2^M mod N where M = lcm(1,2,...,B1), then takes gcd(result-1, N). It prints
the factor or `none` when no factor is found:

```sh
$ ./pollard-p-1.fs 15 5
3
$ ./pollard-p-1.fs 561 10
3
```

## Command line behavior

| Input | Result |
|---|---|
| `./fib.fs 10` | ten terms, exit 0 |
| `./fib.fs` | `usage: fib.fs N` on stderr, exit 2 |
| `./fib.fs xyz` | `fib.fs: N must be a non-negative integer`, exit 2 |
| `./fib.fs -3` | same error, exit 2 |
| `./factorial.fs 20` | one value, exit 0 |
| `./factorial.fs` | `usage: factorial N` on stderr, exit 2 |
| `./factorial.fs xyz` | `factorial: N must be a non-negative integer`, exit 2 |
| `./primes.fs 30` | primes up to 30, exit 0 |
| `./primes.fs` | `usage: primes N` on stderr, exit 2 |
| `./primes.fs xyz` | `primes: N must be a non-negative integer`, exit 2 |
| `./pi.fs 50` | one value, exit 0 |
| `./pi.fs` | `usage: pi N` on stderr, exit 2 |
| `./pi.fs xyz` | `pi: N must be a non-negative integer`, exit 2 |
| `./isprime.fs 97` | `prime`, exit 0 |
| `./isprime.fs 91` | `composite`, exit 0 |
| `./isprime.fs` | `usage: isprime N` on stderr, exit 2 |
| `./isprime.fs xyz` | `isprime: N must be a non-negative integer`, exit 2 |
| `./factor.fs 360` | `360 = 2^3 * 3^2 * 5`, exit 0 |
| `./factor.fs 1` | `factor: N must be an integer >= 2`, exit 2 |
| `./factor.fs xyz` | same message, exit 2 |
| `./rsa.fs 64 12345` | key and round trip, exit 0 |
| `./rsa.fs` | `usage: rsa BITS MESSAGE` on stderr, exit 2 |
| `./rsa.fs 16 5` | `rsa: BITS must be an integer >= 32`, exit 2 |
| `./rsa.fs 64 xyz` | `rsa: MESSAGE must be a non-negative integer`, exit 2 |
| `./ecm.fs 1000036000099 100 5000 40` | one factor, exit 0 |
| `./ecm.fs` | `usage: ecm N [B1 B2 CURVES]` on stderr, exit 2 |
| `./ecm.fs 10` | `ecm: N must be an odd integer >= 15`, exit 2 |
| `./ecm.fs 15 1 1 1` | `ecm: B1, B2, CURVES must be positive and B2 > B1`, exit 2 |
| `./pollard-p-1.fs 15 5` | one factor, exit 0 |
| `./pollard-p-1.fs 561 10` | one factor, exit 0 |
| `./pollard-p-1.fs` | `usage: pollard-p-1 N [B1]` on stderr, exit 2 |
| `./pollard-p-1.fs xyz` | `pollard-p-1: N must be an integer >= 2`, exit 2 |
| `./pollard-p-1.fs 1` | same message, exit 2 |

`./fastfib.fs`, `./factorial.fs`, `./primes.fs`, `./pi.fs`, `./isprime.fs`,
`./factor.fs`, `./rsa.fs`, `./ecm.fs` and `./pollard-p-1.fs` follow the same
rules, with `usage: <program> N` and the matching `<program>: N must be a
non-negative integer` message.

`N` is parsed with gforth's `s>number?`, which follows Forth number syntax. A
`.` inside a number is the double-cell marker, so `3.5` is read as 35. Use
plain decimal integers. `isprime.fs` instead accepts a decimal string of any
length through `s>bn`, so its argument is not limited to one cell.
`rsa.fs` parses BITS with `s>number?` and MESSAGE with `s>bn`.

## Design

The programs are thin clients of `bignum.fs`: value layout, limb
arithmetic (add, subtract, compare, multiply, shift), division (by a cell and
full long division), integer square root, gcd, decimal printing, and decimal
parsing (`s>bn`) live there once. Each call allocates its value blocks on the
heap and frees them on return, so a call cannot disturb another; nothing
lives in globals except the Karatsuba threshold and the print table.

`bignum.fs` stores numbers as little-endian base 10^9 limbs after a two-cell
header (`len`, `cap`). Base 10^9 is the compromise that makes both ends cheap:

- Printing pays a division loop for the top limb only, then three table
  lookups per interior limb.
- The product of two limbs, `(10^9-1)^2`, fits a 64-bit cell, so schoolbook
  multiplication needs no double-cell product handling beyond that.

Four reusable modules sit on top of `bignum.fs`. `modarith.fs` provides
`bn-mod`, `bn-addmod`, `bn-submod`, `bn-mulmod`, `bn-modexp` and
`bn-modinv` (extended Euclid with the Bezout coefficients reduced mod n);
`miller-rabin.fs` provides `bn-mr-prime?` (plus the round helper);
`random.fs` provides `rnd-seed!`, `bn-random-below` and `bn-random` from a
seeded 31-bit LCG; `mont.fs` provides `cell-inv` and `bn-mont-modexp`
(Montgomery REDC in base 10^9). `bn-modexp` uses Montgomery when the modulus
is odd and not a multiple of 5, and the plain square-and-multiply path
otherwise. They are loaded with `require`, return fresh blocks the caller
frees, and are shared by `isprime.fs`, `factor.fs`, `rsa.fs` and
`bignum-test.fs`.

`fib.fs` is the iterative add loop: it keeps two values and prints each one.
`fastfib.fs` walks N's bits from the top with fast doubling:

```text
F(2k)   = F(k) * (2F(k+1) - F(k))
F(2k+1) = F(k)^2 + F(k+1)^2
```

so it performs O(log N) big multiplications instead of O(N) big additions.
Measured with `gforth` 0.7.3 on the machine these were written on:

| N | `fib.fs` (first N terms) | `fastfib` (F(N) only) |
|---|---|---|
| 10,000 | 0.11 s | 0.011 s |
| 20,000 | 0.43 s | 0.014 s |
| 40,000 | 1.7 s | 0.028 s |
| 1,000,000 | — | 3.4 s |

At N = 40,000 the last printed term, F(39999), has 8,359 digits; F(1,000,000)
has 208,988.

`factorial.fs` multiplies 1 through N into one accumulator. A factor that
fits one limb is applied with `bn-mul-cell`; larger factors become bignums
and go through `bn-mul`. On the same machine, 10,000! (35,660 digits) takes
0.54 s and 20,000! (77,338 digits) takes 2.3 s.

`primes.fs` is deliberately the one client that does not use `bignum.fs`: an
Eratosthenes sieve needs one flag per candidate up to N, so the sieve is
cell-sized and holds no big integers. It prints all primes up to 10,000,000
in 0.48 s.

`pi.fs` uses Machin's formula in fixed point:
`pi/4 = 4*arctan(1/5) - arctan(1/239)`. Each `arctan(1/x)` is a scaled
series whose terms come from repeated division by `x^2` and `2k+1`, all by
cell divisors (`bn-divmod-u`). Fifteen guard digits absorb the per-term
truncation; the result is divided back down and printed with the decimal
point after the leading `3`. On the same machine, 1,000 decimal places take
15 ms and 10,000 take 0.85 s.

`isprime.fs` is a thin client of `miller-rabin.fs`: it validates its argument,
parses it with `s>bn` and calls `bn-mr-prime?`. That routine writes
`n-1 = d*2^s`, then for each base `a` computes `a^d mod n` by
square-and-multiply (modular products from `modarith.fs`) and applies the
strong-witness test. The twelve bases 2..37 are deterministic for
`n < 3.3e24`; above that a `prime` verdict is a very strong probabilistic
result. Timings on the same machine: a 39-digit Mersenne prime takes 0.020 s,
100 digits 0.12 s, 157 digits 0.54 s.

`factor.fs` trial-divides by every prime below 100000, then tries a bounded
Fermat split: `a = ceil(sqrt(n))` advanced at most 1000 times, checking
whether `a^2 - n` is a perfect square with `bn-isqrt`. Close factors split
there; otherwise Floyd's rho runs on the cofactor, accumulating products of
`|x-y|` and taking one `bn-gcd` per 128 steps. It recurses while
`bn-mr-prime?` reports the cofactor composite. The random `c` and `x0` come
from `random.fs`, seeded from N; a cycle collapse or a batch gcd equal to N
aborts the attempt and retries with fresh values (20 attempts). Factors are
sorted with `bn-cmp` and grouped into exponents. On the same machine, a 1e12
semiprime splits in 0.017 s, 2^67−1 in 0.11 s, and 40-/60-digit semiprimes
with close factors in 0.03 s / 0.04 s.

`rsa.fs` draws two random odd candidates of `ceil(bits/2 * log10 2)` digits,
tests each with `bn-mr-prime?`, forms `n = p*q` and `phi = (p-1)(q-1)`, and
takes `d = bn-modinv(65537, phi)` (regenerating q while 65537 shares a factor
with phi). The message is encrypted as `m^65537 mod n` and decrypted with
`d`; every value is printed and the last line is `ok` when the round trip
recovers the message. A 256-bit key round-trips in 0.08 s. The seed comes
from the clock and there is no padding: demo only, never for real secrets.

`ecm.fs` runs Lenstra's algorithm on odd N: a random sigma (seeded from N)
defines a Montgomery curve and point through Suyama's parametrization.
Stage 1 multiplies the point by every prime power up to B1 and tests
`gcd(Z, N)`. Stage 2 is Brent–Suyama baby-step/giant-step with D = 128:
baby steps `[j]Q` for `j <= 64`, giant steps `[mD]Q` computed once per m,
and for each prime `q = mD ± j` the cross product
`X_m*Z_j - X_j*Z_m` is accumulated mod N, with one `bn-gcd` per 64
candidates. Defaults are B1 = 2000, B2 = 20000 and 20 curves; a proper
factor prints, otherwise `none`. It remains a correctness demo rather than
a fast factorizer: `2^67-1` is out of reach at these sizes while rho splits
it in 0.1 s.

`pollard-p-1.fs` implements Pollard's p-1 factorization method: compute
`2^M mod N` where `M = lcm(1,2,...,B1)`, then take `gcd(result-1, N)`. If
`N` has a prime factor `p` where `p-1` is `B1`-smooth (all prime factors of
`p-1` are ≤ `B1`), then `p-1` divides `M`, so `2^M ≡ 1 (mod p)` by Fermat's
little theorem and the gcd reveals `p`. The lcm is computed by repeatedly
multiplying by each integer from 2 to `B1` using `bn-mul-cell`. Default
`B1` is 10000. The method complements `ecm.fs` (which finds smooth-2p+1
factors) and `factor.fs` (trial division + Fermat + rho): it's fast for a
specific class of primes where `p-1` is smooth.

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

## Division

`bn-divmod` follows Knuth's Algorithm D in base 10^9. Both operands are first
multiplied by `d = floor(10^9/(b_top+1))`, which raises the divisor's top limb
to at least `10^9/2` (D1); the product cannot grow a limb because
`d*b_top < 10^9`. Each quotient digit is estimated from the two limbs of the
running remainder aligned with the divisor's top limb (D3), clamped to
`10^9-1`, then corrected by comparing `qhat*v` against the remainder — at
most two corrections. The remainder is divided back by `d` at the end, and
all scratch blocks are freed before returning.

## Tests

`bignum-test.fs` asserts formatting (zero, limb boundaries, zero-padded
interior limbs), carries, borrows, comparisons, multiplication, operand
aliasing, decimal parsing, shifts, division by a cell, full division (known
values, `a < b`, `a = b`, multi-limb divisors, and `a = q*b + r`, `r < b` on
pseudo-random operands), gcd, modular arithmetic (`bn-mod`, `bn-addmod`,
`bn-submod`, `bn-mulmod`, `bn-modexp`, `bn-modinv`), seeded random bignums
(range, nonzero, reproducibility), integer square roots (known values and
`r^2 <= n < (r+1)^2` on random operands), Montgomery-vs-plain exponentiation
(both direct and through the dispatcher, on random odd moduli not divisible
by 5), Miller-Rabin (including Carmichael numbers and a Mersenne prime), and
F(100):

```sh
gforth bignum-test.fs
```

It prints `160 checks ok` and exits 0, or reports each failing check and
exits 1.

The demo programs have their own golden-output runner:

```sh
./run-tests.sh
```

It runs 66 cases across the ten programs: known outputs, large-output
lengths (1000!, 1000 pi digits, the pi(10^6) prime count), RSA round trips,
Pollard p-1 factorization, and every usage/error path, checking stdout, exit
status and the stderr message.

## License

MIT. See [LICENSE](LICENSE). Use, copy, modify and redistribute freely; keep
the copyright notice. No other condition.

## How the shebang works

gforth defines `#!` as an immediate word that posts `\`:
`POSTPONE \ ; immediate`. So the first line is both a Unix shebang and a Forth
comment, and a file can be a shell executable and a valid gforth program at
once. The space after `#!` matters: without it the first token is
`#!/opt/homebrew/bin/gforth`, and gforth reports an undefined word.
