#! /opt/homebrew/bin/gforth
require ./bignum.fs

\ pi — print pi to N decimal places.
\ Usage: pi N
\
\ Machin: pi/4 = 4*arctan(1/5) - arctan(1/239), evaluated in fixed point
\ with S = 10^(N+guard).  Each arctan is
\
\   S/x, then repeatedly S/5^(2k+1)/(2k+1) with alternating signs;
\
\ every division is by a cell, so the big division path is never needed.
\ Guard digits absorb the per-term truncation (each < 1 unit of S).

\ 10^u as a fresh bignum
: power10 ( u -- bn )
  { u } 0 { p }
  u 1+ allocate throw to p
  p u 1+ [char] 0 fill
  [char] 1 p c!
  p u 1+ s>bn
  p free throw ;

\ floor(S*arctan(1/x)) for cell x, using cap limbs; allocates the result
: arctan-inv ( x s cap -- sum )
  { x s cap } 0 0 0 0 0 0 0 0 { p q sum t x2 d k }
  x s bn-divmod-u to q drop
  q to p
  cap bn-alloc to sum
  p sum bn-copy
  x x * to x2
  1 to k
  begin
    x2 p bn-divmod-u to q drop
    p bn-free  q to p
    p bn-len@ 0<>
  while
    2 k * 1+ to d
    d p bn-divmod-u to t drop
    t bn-len@ 0= if
      t bn-free  p bn-free  sum exit
    then
    k 2 mod 1 = if
      sum t sum bn-sub
    else
      sum t sum bn-add
    then
    t bn-free
    k 1+ to k
  repeat
  p bn-free
  sum ;

: pi-digits ( n -- )
  { n } 0 0 0 0 0 0 0 0 { guard cap s a b r q u }
  15 to guard
  n 0 max to n
  n guard + 9 / 4 + to cap
  n guard + power10 to s
  5 s cap arctan-inv to a
  239 s cap arctan-inv to b
  cap 1+ bn-alloc to r
  cap 1+ bn-alloc to q
  16 a r bn-mul-cell
  4 b q bn-mul-cell
  r q r bn-sub
  guard 0 ?do
    10 r bn-divmod-u to q drop
    r bn-free
    q to r
  loop
  r bn-len@ 9 * 1+ allocate throw to q
  r q bn>string to u
  q c@ emit
  n 0> if [char] . emit q 1+ u 1- type then
  cr
  q free throw
  r bn-free
  a bn-free  b bn-free  s bn-free ;

: usage ( -- )
  s" usage: pi N" stderr write-line drop
  2 (bye) ;

: main ( -- )
  next-arg
  dup 0= if 2drop usage then
  s>number? 0= if
    s" pi: N must be a non-negative integer" stderr write-line drop
    2 (bye)
  then
  drop
  dup 0< if
    s" pi: N must be a non-negative integer" stderr write-line drop
    2 (bye)
  then
  pi-digits ;

main
bye
