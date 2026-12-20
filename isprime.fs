#! /opt/homebrew/bin/gforth
require ./miller-rabin.fs

\ isprime — test a decimal integer for primality.
\ Usage: isprime N
\
\ N is parsed with s>bn, so the input is limited only by time and
\ memory.  The test itself is bn-mr-prime? from miller-rabin.fs: the
\ twelve bases 2..37 make it deterministic below 3.3e24; above that a
\ pass is a very strong probabilistic result.

: dec-digit? ( c -- flag )
  dup [char] 0 >= swap [char] 9 <= and ;

: digits? ( a u -- flag )
  { a u } u 0= if 0 exit then
  1 { ok }
  u 0 ?do
    a i + c@ dec-digit? 0= if 0 to ok leave then
  loop
  ok ;

: report ( flag -- )
  if ." prime" else ." composite" then cr ;

: usage ( -- )
  s" usage: isprime N" stderr write-line drop
  2 (bye) ;

: main ( -- )
  next-arg
  dup 0= if 2drop usage then
  2dup digits? 0= if
    s" isprime: N must be a non-negative integer" stderr write-line drop
    2 (bye)
  then
  s>bn
  dup bn-mr-prime?
  report
  bn-free ;

main
bye
