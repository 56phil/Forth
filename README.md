# Fibonacci in gforth

Two GNU Forth (gforth) scripts that print the first N Fibonacci numbers, with
arbitrary precision. Everything here is Forth for gforth: each script starts
with a shebang that runs gforth, and every example below is either
`./script N` (the shebang execs gforth) or `gforth script N`.

## Requirements

- gforth. Written and tested with gforth 0.7.3 (Homebrew, macOS):

  ```sh
  brew install gforth
  ```

- The shebang line is `#! /opt/homebrew/bin/gforth`. If gforth lives
  elsewhere, change that line or run the scripts through the interpreter, as
  in the `gforth script N` examples.

Both files are executable (`chmod +x` is already applied in the repository).

## Usage

All four of these do the same thing, because line 1 makes the scripts
directly executable by gforth:

```sh
./fibi 10
./FastFibi 10
gforth fibi 10
gforth FastFibi 10
```

```
0 1 1 2 3 5 8 13 21 34
```

`N` is the number of terms printed, F(0) through F(N-1).

```sh
$ ./FastFibi 20
0 1 1 2 3 5 8 13 21 34 55 89 144 233 377 610 987 1597 2584 4181
```

```sh
$ gforth fibi 5
0 1 1 2 3
```

`0` prints an empty line. `1` prints `0`.

## Command line behavior

| Input | Result |
|---|---|
| `./FastFibi 10` | ten terms, exit 0 |
| `./FastFibi` | `usage: FastFibi N` on stderr, exit 2 |
| `./FastFibi xyz` | `FastFibi: N must be a non-negative integer`, exit 2 |
| `./FastFibi -3` | same error, exit 2 |

`N` is parsed with gforth's `s>number?`, which follows Forth number syntax. A
`.` inside a number is the double-cell marker, so `3.5` is read as 35. Use
plain decimal integers.

## Which script

`fibi` keeps numbers in base 10^9 limbs and prints each limb with nine
divisions. `FastFibi` keeps base 10^4 limbs and prints them from a 4-digit
table built at load time, which is where its speed comes from. Measured on the
machine these were written on:

| N | `fibi` | `FastFibi` |
|---|---|---|
| 10,000 | 0.38 s | 0.16 s |
| 20,000 | 1.53 s | 0.62 s |
| 40,000 | 6.2 s | 2.59 s |

Both are arbitrary precision: at N = 40,000 the last term, F(39999), has 8,359
digits. Neither uses global variables; each call allocates its state block and
number buffers on the heap and frees them on return, so a call cannot disturb
another.

## How the shebang works

gforth defines `#!` as an immediate word that posts `\`:
`POSTPONE \ ; immediate`. So the first line is both a Unix shebang and a Forth
comment, and a file can be a shell executable and a valid gforth program at
once. The space after `#!` matters: without it the first token is
`#!/opt/homebrew/bin/gforth`, and gforth reports an undefined word.
