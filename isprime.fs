#! /opt/homebrew/bin/gforth
require ./bignum.fs

\ isprime — test a decimal integer for primality with Miller-Rabin.
\ Usage: isprime N
\
\ N is parsed with s>bn, so the input is limited only by time and memory.
\ Each round computes a^(n-1) = 1 (mod n) through the decomposition
\ n-1 = d*2^s and the usual strong witness check.  The twelve bases
\ 2..37 make the test deterministic below 3.3e24; above that a pass is
\ a very strong probabilistic result.

\ r = a mod n, fresh bignum
: bn-mod ( a n -- r )
  { a n } 0 0 { r q }
  a n bn-divmod to q to r
  q bn-free
  r ;

\ r = (a*b) mod n, fresh bignum
: bn-mulmod ( a b n -- r )
  { a b n } 0 0 0 { p r q }
  a @ b @ + 1 + bn-alloc to p
  a b p bn-mul
  p n bn-divmod to q to r
  q bn-free  p bn-free
  r ;

\ r = base^exp mod n, fresh bignum
: bn-modexp ( base exp n -- r )
  { base exp n } 0 0 0 0 0 { e res b q r }
  exp bn-len@ 1+ bn-alloc to e
  exp e bn-copy
  n @ 1+ bn-alloc to res
  1 res bn-set-u
  base n bn-mod to b
  begin e bn-len@ 0<> while
    2 e bn-divmod-u to q
    e bn-free  q to e
    if
      res b n bn-mulmod to r
      res bn-free  r to res
    then
    b b n bn-mulmod to r
    b bn-free  r to b
  repeat
  b bn-free  e bn-free
  res ;

: bn-one? ( bn -- flag )
  { x } x @ 1 = if x 0 bn-limb@ 1 = else 0 then ;

\ one strong-probable-prime round; true means the base does not refute n
: mr-round ( n n1 d s base -- flag )
  { n n1 d s base } 0 0 0 { b x q }
  base n bn-mod to b
  b bn-len@ 0= if b bn-free 1 exit then
  b d n bn-modexp to x
  b bn-free
  x bn-one?  x n1 bn-cmp 0= or if x bn-free 1 exit then
  s 1- 0 ?do
    x x n bn-mulmod to q
    x bn-free  q to x
    x n1 bn-cmp 0= if x bn-free unloop 1 exit then
    x bn-one? if x bn-free unloop 0 exit then
  loop
  x bn-free 0 ;

create mr-bases 2 , 3 , 5 , 7 , 11 , 13 , 17 , 19 , 23 , 29 , 31 , 37 ,

: is-prime? ( n -- flag )
  { n } 0 0 0 0 0 0 0 { one n1 d s q t ok }
  n @ 0= if 0 exit then
  n bn-one? if 0 exit then
  n @ 1 = if
    n 0 bn-limb@ 2 = if 1 exit then
    n 0 bn-limb@ 2 < if 0 exit then
  then
  n 0 bn-limb@ 1 and 0= if 0 exit then
  n @ 1+ bn-alloc to n1
  n n1 bn-copy
  1 bn-alloc to one
  1 one bn-set-u
  n1 one n1 bn-sub
  n1 @ bn-alloc to d
  n1 d bn-copy
  0 to s
  begin d 0 bn-limb@ 1 and 0= while
    2 d bn-divmod-u to q drop
    d bn-free  q to d
    s 1+ to s
  repeat
  1 bn-alloc to t
  1 to ok
  12 0 ?do
    mr-bases i cells + @ t bn-set-u
    n n1 d s t mr-round 0= if
      0 to ok
      leave
    then
  loop
  t bn-free  d bn-free  n1 bn-free  one bn-free
  ok ;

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
  dup is-prime?
  report
  bn-free ;

main
bye
