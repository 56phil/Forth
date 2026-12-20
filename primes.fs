#! /opt/homebrew/bin/gforth

\ primes — print every prime <= N, space-separated.
\ Usage: primes N
\
\ Eratosthenes sieve with one byte per candidate.  The sieve is
\ cell-sized on purpose and does not use bignum.fs: a flag per integer
\ up to N is already the compact representation, and N must fit the
\ address space anyway.

: sieve ( n -- )
  { n } 0 0 0 { flags p k }
  n 1+ allocate throw to flags
  flags n 1+ 1 fill
  0 flags c!
  n 1 >= if 0 flags 1+ c! then
  2
  begin dup dup * n <= while
    dup flags + c@ if
      dup to p
      p p * to k
      begin k n <= while
        k flags + 0 swap c!
        k p + to k
      repeat
    then
    1+
  repeat
  drop
  2
  begin dup n <= while
    dup flags + c@ if
      dup 2 <> if space then
      dup 0 .r
    then
    1+
  repeat
  drop
  cr
  flags free throw ;

: usage ( -- )
  s" usage: primes N" stderr write-line drop
  2 (bye) ;

: main ( -- )
  next-arg
  dup 0= if 2drop usage then
  s>number? 0= if
    s" primes: N must be a non-negative integer" stderr write-line drop
    2 (bye)
  then
  drop
  dup 0< if
    s" primes: N must be a non-negative integer" stderr write-line drop
    2 (bye)
  then
  sieve ;

main
bye
