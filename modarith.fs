#! /opt/homebrew/bin/gforth
require ./bignum.fs
require ./mont.fs

\ Modular arithmetic on bignums.  Every routine returns a fresh value
\ block (caller frees); the modulus must be > 0, and addmod/submod
\ expect operands already reduced below the modulus.

\ r = a mod n
: bn-mod ( a n -- r )
  { a n } 0 0 { r q }
  a n bn-divmod to q to r
  q bn-free
  r ;

\ r = (a*b) mod n
: bn-mulmod ( a b n -- r )
  { a b n } 0 0 0 { p r q }
  a @ b @ + 1 + bn-alloc to p
  a b p bn-mul
  p n bn-divmod to q to r
  q bn-free  p bn-free
  r ;

\ r = (a+b) mod n
: bn-addmod ( a b n -- r )
  { a b n } 0 { r }
  a @ b @ max n @ max 1+ bn-alloc to r
  a b r bn-add
  r n bn-cmp 0>= if r n r bn-sub then
  r ;

\ r = (a-b) mod n
: bn-submod ( a b n -- r )
  { a b n } 0 { r }
  a @ b @ max n @ max 1+ bn-alloc to r
  a b bn-cmp 0< if
    a n r bn-add
    r b r bn-sub
  else
    a b r bn-sub
  then
  r ;

\ r = base^exp mod n, by square-and-multiply over exp's low bits
: bn-modexp-plain ( base exp n -- r )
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

\ Montgomery needs gcd(n, radix) = 1: n odd and not a multiple of 5.
: bn-modexp ( base exp n -- r )
  { base exp n }
  n 0 bn-limb@ 1 and
  n 0 bn-limb@ 5 mod 0<> and
  if base exp n bn-mont-modexp else base exp n bn-modexp-plain then ;

\ x = a^-1 mod n with 0 <= x < n; a and n must be coprime.
\ Extended Euclid with the coefficients kept reduced mod n.
: bn-modinv ( a n -- x )
  { a n } 0 0 0 0 0 0 0 0 0 { r0 r1 s0 s1 q rem t u s }
  n @ bn-alloc to r0
  n r0 bn-copy
  a n bn-mod to r1
  1 bn-alloc to s0
  1 bn-alloc to s1
  1 s1 bn-set-u
  begin r1 bn-len@ 0<> while
    r0 r1 bn-divmod to q to rem
    r0 bn-free  r1 to r0  rem to r1
    q @ s1 @ * 1 + bn-alloc to t
    q s1 t bn-mul
    t n bn-mod to u
    s0 u n bn-submod to s
    t bn-free  u bn-free  q bn-free
    s0 bn-free  s1 to s0  s to s1
  repeat
  r0 bn-one? 0= if
    s" bn-modinv: operands are not coprime" stderr write-line drop
    r0 bn-free r1 bn-free s0 bn-free s1 bn-free
    1 throw
  then
  r0 bn-free  r1 bn-free  s1 bn-free
  s0 ;
