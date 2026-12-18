#! /opt/homebrew/bin/gforth
require ./bignum.fs

\ fastfib — print F(N) by fast doubling.
\ Usage: fastfib N
\
\ F(2k)   = F(k) * (2*F(k+1) - F(k))
\ F(2k+1) = F(k)^2 + F(k+1)^2
\
\ Walk N's bits from the top; each bit costs three multiplications and a
\ handful of adds, so the run is O(log N) big multiplications instead of
\ O(N) big additions.

\ room for F(N+1): digits ~= (N+1)*0.208988, 9 digits per limb
: fib-limbs ( n -- u ) 1+ 208988 * 1000000 / 9 / 4 + ;

: bit-count ( n -- u )
  { n } 0 { k }
  begin n 0<> while
    n 2/ to n
    k 1+ to k
  repeat
  k ;

: fastfib ( n -- )
  { n } 0 0 0 0 0 0 0 0 0 0 { cap a b d e u v t w i }
  n 0 max to n
  n fib-limbs to cap
  cap bn-alloc to a
  cap bn-alloc to b
  cap bn-alloc to d
  cap bn-alloc to e
  cap bn-alloc to u
  cap bn-alloc to v
  cap bn-alloc to t
  cap bn-alloc to w
  0 a bn-set-u
  1 b bn-set-u
  n bit-count 1- to i
  begin i 0>= while
    b b t bn-add
    t a t bn-sub
    a t d bn-mul
    a a u bn-mul
    b b v bn-mul
    u v e bn-add
    n i rshift 1 and 0<> if
      e a bn-copy
      d e w bn-add
      w b bn-copy
    else
      d a bn-copy
      e b bn-copy
    then
    i 1- to i
  repeat
  a bn.
  cr
  a bn-free  b bn-free  d bn-free  e bn-free
  u bn-free  v bn-free  t bn-free  w bn-free ;

: usage ( -- )
  s" usage: fastfib N" stderr write-line drop
  2 (bye) ;

: main ( -- )
  next-arg
  dup 0= if 2drop usage then
  s>number? 0= if
    s" fastfib: N must be a non-negative integer" stderr write-line drop
    2 (bye)
  then
  drop
  dup 0< if
    s" fastfib: N must be a non-negative integer" stderr write-line drop
    2 (bye)
  then
  fastfib ;

main
bye
