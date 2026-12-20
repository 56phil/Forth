#! /opt/homebrew/bin/gforth
require ./modarith.fs

\ Miller-Rabin primality for bignums.  A pass with the twelve bases
\ 2..37 is deterministic below 3.3e24; above that it is a very strong
\ probabilistic result.

: bn-one? ( x -- flag )
  { x } x @ 1 = if x 0 bn-limb@ 1 = else 0 then ;

create mr-bases 2 , 3 , 5 , 7 , 11 , 13 , 17 , 19 , 23 , 29 , 31 , 37 ,

\ one strong-probable-prime round; true means the base does not refute n
: bn-mr-round ( n n1 d s base -- flag )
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

\ probable primality of n; true for 0 or 1 is impossible, they are caught
: bn-mr-prime? ( n -- flag )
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
    n n1 d s t bn-mr-round 0= if
      0 to ok
      leave
    then
  loop
  t bn-free  d bn-free  n1 bn-free  one bn-free
  ok ;
