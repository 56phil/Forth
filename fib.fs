#! /opt/homebrew/bin/gforth
require ./bignum.fs

\ fib.fs — print the first N Fibonacci numbers, arbitrary precision.
\ Usage: fib.fs N
\
\ Thin client of bignum.fs: the arithmetic and decimal formatting live
\ there.  Each call owns its three value blocks and frees them on return.

\ limbs needed for F(n-1): digits ~= n*0.208988, 9 digits per limb
: fib-limbs ( n -- u ) 208988 * 1000000 / 9 / 3 + ;

: fib ( n -- )
  0 0 0 0 { n cap fa fb fc }
  n 0 max to n
  n fib-limbs to cap
  cap bn-alloc to fa
  cap bn-alloc to fb
  cap bn-alloc to fc
  0 fa bn-set-u
  1 fb bn-set-u
  n 0 ?do
    i if space then
    fa bn.
    fa fb fc bn-add
    fb fa bn-copy
    fc fb bn-copy
  loop
  cr
  fa bn-free  fb bn-free  fc bn-free ;

: usage ( -- )
  s" usage: fib.fs N" stderr write-line drop
  2 (bye) ;

: main ( -- )
  next-arg
  dup 0= if 2drop usage then
  s>number? 0= if
    s" fib.fs: N must be a non-negative integer" stderr write-line drop
    2 (bye)
  then
  drop
  dup 0< if
    s" fib.fs: N must be a non-negative integer" stderr write-line drop
    2 (bye)
  then
  fib ;

main
bye
