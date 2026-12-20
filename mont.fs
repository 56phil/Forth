#! /opt/homebrew/bin/gforth
require ./bignum.fs

\ Montgomery arithmetic in base 10^9, for odd moduli coprime to 5.
\ REDC(T) returns T*R^-1 mod n with R = 10^(9*len(n)); all inputs and
\ outputs are ordinary (not Montgomery) values only at the encode/decode
\ boundary of bn-mont-modexp.

\ inverse of a modulo m, gcd(a,m) = 1, 0 < a < m
: cell-inv ( a m -- x )
  { a m } 0 0 0 0 0 0 { r0 r1 s0 s1 q t }
  m to r0  a to r1  0 to s0  1 to s1
  begin r1 0<> while
    r0 r1 / to q
    r0 r1 mod to t  r1 to r0  t to r1
    s0 q s1 * - to t  s1 to s0  t to s1
  repeat
  s0 m mod dup 0< if m + then ;

\ REDC of t (2k+2 limbs, zero-padded) mod n; consumes t
: bn-mont-redc ( t n n0inv k -- r )
  { t n n0inv k } 0 0 0 0 0 0 0 0 { off i2 m mn carry v r len }
  k 0 ?do
    i to off
    t off bn-limb@ n0inv * bn-radix mod to m
    k 1+ bn-alloc to mn
    m n mn bn-mul-cell
    mn bn-len@ to len
    0 to carry
    len 0 ?do
      t off i + bn-limb@ mn i bn-limb@ + carry + to v
      v bn-radix mod t off i + bn-limb!
      v bn-radix / to carry
    loop
    len to i2
    begin carry 0<> while
      t off i2 + bn-limb@ carry + to v
      v bn-radix mod t off i2 + bn-limb!
      v bn-radix / to carry
      i2 1+ to i2
    repeat
    mn bn-free
  loop
  k 1+ bn-alloc to r
  k 1+ 0 ?do
    t k i + bn-limb@ r i bn-limb!
  loop
  k 1+ r bn-len!
  r bn-trim
  t bn-free
  r n bn-cmp 0>= if r n r bn-sub then
  r ;

\ Montgomery product REDC(a*b); a and b are already Montgomery forms
: bn-mont-mul ( a b n n0inv k -- r )
  { a b n n0inv k } 0 { t }
  k 2* 2 + bn-alloc to t
  k 2* 2 + 0 ?do 0 t i bn-limb! loop
  a b t bn-mul
  t n n0inv k bn-mont-redc ;

\ base^exp mod n for odd n not divisible by 5; allocates r
: bn-mont-modexp ( base exp n -- r )
  { base exp n } 0 0 0 0 0 0 0 0 0 0 0 0
  { k n0inv e res b r2 q t rblk rmod one tmp }
  n @ to k
  n 0 bn-limb@ bn-radix cell-inv
  bn-radix swap - bn-radix mod to n0inv
  k 1+ bn-alloc to rblk
  k 1+ 0 ?do 0 rblk i bn-limb! loop
  1 rblk k bn-limb!
  k 1+ rblk bn-len!
  rblk n bn-divmod to q to rmod
  q bn-free  rblk bn-free
  rmod @ 2* 2 + bn-alloc to t
  rmod rmod t bn-mul
  t n bn-divmod to q to r2
  q bn-free  t bn-free
  base n bn-divmod to q to b
  q bn-free
  b r2 n n0inv k bn-mont-mul to tmp
  b bn-free  tmp to b
  rmod @ bn-alloc to res
  rmod res bn-copy
  1 bn-alloc to one
  1 one bn-set-u
  exp @ 1+ bn-alloc to e
  exp e bn-copy
  begin e bn-len@ 0<> while
    2 e bn-divmod-u to q
    e bn-free  q to e
    if
      res b n n0inv k bn-mont-mul to tmp
      res bn-free  tmp to res
    then
    b b n n0inv k bn-mont-mul to tmp
    b bn-free  tmp to b
  repeat
  res one n n0inv k bn-mont-mul to tmp
  res bn-free  tmp to res
  e bn-free  b bn-free  r2 bn-free  rmod bn-free  one bn-free
  res ;
