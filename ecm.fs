#! /opt/homebrew/bin/gforth
require ./modarith.fs
require ./random.fs

\ ecm — find a factor of an odd integer with Lenstra's elliptic-curve
\ method (stage 1, Montgomery curves, XZ coordinates).
\ Usage: ecm N [B1 CURVES]
\
\ Defaults: B1 = 2000, CURVES = 20.  Prints the found factor, or "none".
\ The seed comes from N, so a run is reproducible.

: cell-bn ( u -- bn )
  { u } 0 { b }
  1 bn-alloc to b
  u b bn-set-u
  b ;

: cube-mod ( a n -- a3 )
  { a n } 0 0 { t r }
  a a n bn-mulmod to t
  t a n bn-mulmod to r
  t bn-free
  r ;

\ u = sigma^2 - 5, v = 4*sigma (mod n)
: suyama-uv ( sigma n -- u v )
  { sigma n } 0 0 0 0 0 { c5 s2 u v v0 }
  5 cell-bn to c5
  sigma sigma n bn-mulmod to s2
  s2 c5 n bn-submod to u
  sigma @ 1 + bn-alloc to v0
  4 sigma v0 bn-mul-cell
  v0 n bn-mod to v
  v0 bn-free
  c5 bn-free
  u v ;

\ A24 = (v-u)^3 (3u+v) / (16 u^3 v) mod n; a zero-length block on failure
: suyama-a24 ( u v n -- a24 )
  { u v n } 0 0 0 0 0 0 0 0 0 0 0 0 0 0 0 0 0 0
  { u3 v3 t t3 w w1 num den g inv d1 d2 c3 c4 a24 }
  u n cube-mod to u3
  v n cube-mod to v3
  v u n bn-submod to t
  t n cube-mod to t3
  3 cell-bn to c3
  4 cell-bn to c4
  c3 u n bn-mulmod to w1
  w1 v n bn-addmod to w
  t3 w n bn-mulmod to num
  u3 v n bn-mulmod to d1
  c4 d1 n bn-mulmod to d2
  c4 d2 n bn-mulmod to den
  den n bn-gcd to g
  g bn-one? 0= if
    g bn-free  u3 bn-free  v3 bn-free  t bn-free  t3 bn-free
    w bn-free  w1 bn-free  num bn-free  den bn-free  d1 bn-free
    d2 bn-free  c3 bn-free  c4 bn-free
    0 bn-alloc exit
  then
  g bn-free
  den n bn-modinv to inv
  num inv n bn-mulmod to a24
  u3 bn-free  v3 bn-free  t bn-free  t3 bn-free  w bn-free
  w1 bn-free  num bn-free  den bn-free  inv bn-free  d1 bn-free
  d2 bn-free  c3 bn-free  c4 bn-free
  a24 ;

\ (x2:z2) = 2*(x:z) on By^2 = x^3 + A x^2 + x, with A24 = (A+2)/4
: pt-dbl ( x z a24 n -- x2 z2 )
  { x z a24 n } 0 0 0 0 0 { a b c d e }
  x z n bn-addmod to a
  x z n bn-submod to b
  a a n bn-mulmod to c
  b b n bn-mulmod to d
  c d n bn-mulmod to e
  c d n bn-submod to a
  a a24 n bn-mulmod to b
  d b n bn-addmod to c
  a c n bn-mulmod to d
  a bn-free  b bn-free  c bn-free
  e d ;

\ (x1:z1) + (x2:z2) with difference (xd:zd)
: pt-add ( x1 z1 x2 z2 xd zd n -- x' z' )
  { x1 z1 x2 z2 xd zd n } 0 0 0 0 0 0 0 0 { a b c d e f g h }
  x1 z1 n bn-submod to a
  x2 z2 n bn-addmod to b
  a b n bn-mulmod to c
  x1 z1 n bn-addmod to d
  x2 z2 n bn-submod to e
  d e n bn-mulmod to f
  c f n bn-addmod to g
  g g n bn-mulmod to a
  a zd n bn-mulmod to g
  c f n bn-submod to h
  h h n bn-mulmod to b
  b xd n bn-mulmod to h
  a bn-free  b bn-free  c bn-free  d bn-free  e bn-free  f bn-free
  g h ;

\ k*(x:z) by a Montgomery ladder, k >= 1
: pt-mul ( x z k a24 n -- x' z' )
  { x z k a24 n } 0 0 0 0 0 0 0 0 0 0 0
  { r0x r0z r1x r1z px pz h i t nx nz }
  x @ bn-alloc to px  x px bn-copy
  z @ bn-alloc to pz  z pz bn-copy
  px @ bn-alloc to r0x  px r0x bn-copy
  pz @ bn-alloc to r0z  pz r0z bn-copy
  px pz a24 n pt-dbl to nz to nx
  nx to r1x  nz to r1z
  0 to h
  k to t
  begin t 1 > while t 2/ to t  h 1+ to h repeat
  h 1- to i
  begin i 0>= while
    k i rshift 1 and 0= if
      r0x r0z a24 n pt-dbl to nz to nx
      r0x bn-free  r0z bn-free
      nx to r0x  nz to r0z
      r0x r0z r1x r1z px pz n pt-add to nz to nx
      r1x bn-free  r1z bn-free
      nx to r1x  nz to r1z
    else
      r1x r1z a24 n pt-dbl to nz to nx
      r1x bn-free  r1z bn-free
      nx to r1x  nz to r1z
      r0x r0z r1x r1z px pz n pt-add to nz to nx
      r0x bn-free  r0z bn-free
      nx to r0x  nz to r0z
    then
    i 1- to i
  repeat
  r1x bn-free  r1z bn-free  px bn-free  pz bn-free
  r0x r0z ;

\ primes up to limit as a byte flag array (caller frees)
: sieve-flags ( limit -- flags )
  { b2 } 0 { q }
  b2 1+ allocate throw to q
  q b2 1+ 1 fill
  0 q c!
  0 q 1+ c!
  2
  begin dup dup * b2 <= while
    dup q + c@ if
      dup dup *
      begin dup b2 <= while
        dup q + 0 swap c!
        over +
      repeat
      drop
    then
    1+
  repeat
  drop
  q ;

\ stage 1: multiply (x:z) by every prime power <= b1; returns the point
: ecm-stage1 ( x z a24 n b1 -- x' z' )
  { x z a24 n b1 } 0 0 0 0 0 { q p qpow nx nz }
  b1 sieve-flags to q
  2
  begin dup b1 <= while
    dup q + c@ if
      dup to p
      p to qpow
      begin qpow p * b1 <= while qpow p * to qpow repeat
      x z qpow a24 n pt-mul to nz to nx
      x bn-free  z bn-free
      nx to x  nz to z
    then
    1+
  repeat
  drop
  q free throw
  x z ;

64 constant brent-half
128 constant brent-d

: free-baby ( tab -- )
  { t } brent-half 1+ 1 ?do
    t i 2* cells + @ bn-free
    t i 2* 1+ cells + @ bn-free
  loop
  t free throw ;

\ stage 2: Brent-Suyama BSGS.  For each prime q in (b1,b2], write
\ q = m*D +/- j and test the x-coordinate equality [mD]Q = +/-[j]Q
\ through the cross products of the baby steps [j]Q and the giant
\ steps [mD]Q; products accumulate mod n and a gcd runs every 64 steps.
: ecm-stage2 ( x z a24 n b1 b2 -- d )
  { x z a24 n b1 b2 } 0 0 0 0 0 0 0 0 0 0 0 0 0 0
  { q acc g gx gz dx dz tab m c1 c2 c j gm }
  b2 sieve-flags to q
  1 bn-alloc to acc
  1 acc bn-set-u
  x z brent-d a24 n pt-mul to dz to dx
  brent-half 2* 2 + cells allocate throw to tab
  brent-half 1+ 1 ?do
    x z i a24 n pt-mul to c2 to c1
    c1 tab i 2* cells + !
    c2 tab i 2* 1+ cells + !
  loop
  -1 to gm
  -1 to m
  2
  begin dup b2 <= while
    dup q + c@ if
      dup b1 > if
        dup brent-half + brent-d / to m
        dup m brent-d * - abs to j
        m gm <> if
          gx 0<> if gx bn-free gz bn-free then
          m 0= if
            1 cell-bn to gx
            1 bn-alloc to gz
          else
            dx dz m a24 n pt-mul to gz to gx
          then
          m to gm
        then
        gx tab j 2* cells + @ n bn-mulmod to c1
        tab j 2* 1+ cells + @ gz n bn-mulmod to c2
        c1 c2 n bn-submod to c
        acc c n bn-mulmod to g
        acc bn-free  g to acc
        c1 bn-free  c2 bn-free  c bn-free
      then
    then
    dup 127 and 0= if
      acc n bn-gcd to g
      g bn-one? 0= if
        g n bn-cmp 0<> if
          q free throw  tab free-baby  acc bn-free
          gx 0<> if gx bn-free gz bn-free then
          dx bn-free  dz bn-free  x bn-free  z bn-free
          g exit
        then
        g bn-free
        q free throw  tab free-baby  acc bn-free
        gx 0<> if gx bn-free gz bn-free then
        dx bn-free  dz bn-free  x bn-free  z bn-free
        0 bn-alloc exit
      then
      g bn-free
    then
    1+
  repeat
  drop
  acc n bn-gcd to g
  q free throw  tab free-baby  acc bn-free
  gx 0<> if gx bn-free gz bn-free then
  dx bn-free  dz bn-free  x bn-free  z bn-free
  g bn-one? if g bn-free 0 bn-alloc exit then
  g n bn-cmp 0= if g bn-free 0 bn-alloc exit then
  g ;

\ one curve: stage 1 then stage 2; a proper factor or a zero-length block
: ecm-curve ( n sigma b1 b2 -- d )
  { n sigma b1 b2 } 0 0 0 0 0 0 0 { u v a24 x z g d }
  sigma n suyama-uv to v to u
  u n cube-mod to x
  v n cube-mod to z
  u v n suyama-a24 to a24
  a24 bn-len@ 0= if
    u bn-free  v bn-free  a24 bn-free  x bn-free  z bn-free
    0 bn-alloc exit
  then
  x z a24 n b1 ecm-stage1 to z to x
  z n bn-gcd to g
  g bn-one? 0= if
    g n bn-cmp 0<> if
      u bn-free  v bn-free  a24 bn-free  x bn-free  z bn-free
      g exit
    then
    g bn-free
    u bn-free  v bn-free  a24 bn-free  x bn-free  z bn-free
    0 bn-alloc exit
  then
  g bn-free
  x z a24 n b1 b2 ecm-stage2 to d
  u bn-free  v bn-free  a24 bn-free
  d ;

: ecm-find ( n b1 b2 curves -- d )
  { n b1 b2 curves } 0 0 0 { sigma d c6 }
  6 cell-bn to c6
  curves 0 ?do
    begin
      n bn-random to sigma
      sigma c6 bn-cmp 0>=
    until
    n sigma b1 b2 ecm-curve to d
    sigma bn-free
    d bn-len@ 0<> if
      unloop c6 bn-free d exit
    then
    d bn-free
  loop
  c6 bn-free
  0 bn-alloc ;

: dec-digit? ( c -- flag )
  dup [char] 0 >= swap [char] 9 <= and ;

: digits? ( a u -- flag )
  { a u } u 0= if 0 exit then
  1 { ok }
  u 0 ?do
    a i + c@ dec-digit? 0= if 0 to ok leave then
  loop
  ok ;

: usage ( -- )
  s" usage: ecm N [B1 B2 CURVES]" stderr write-line drop
  2 (bye) ;

: bad-n ( -- )
  s" ecm: N must be an odd integer >= 15" stderr write-line drop
  2 (bye) ;

: bad-arg ( -- )
  s" ecm: B1, B2, CURVES must be positive and B2 > B1" stderr write-line drop
  2 (bye) ;

: main ( -- )
  0 0 0 0 0 { n b1 b2 curves d }
  2000 to b1
  20000 to b2
  20 to curves
  next-arg
  dup 0= if 2drop usage then
  2dup digits? 0= if 2drop bad-n then
  s>bn to n
  n bn-len@ 0= if bad-n then
  n 0 bn-limb@ 1 and 0= if bad-n then
  n bn-len@ 1 = if n 0 bn-limb@ 15 < if bad-n then then
  next-arg
  dup 0= if
    2drop
  else
    2dup digits? 0= if 2drop bad-arg then
    s>number? 0= if 2drop bad-arg then
    drop dup 2 < if bad-arg then
    to b1
    next-arg dup 0= if 2drop usage then
    2dup digits? 0= if 2drop bad-arg then
    s>number? 0= if 2drop bad-arg then
    drop dup b1 <= if bad-arg then
    to b2
    next-arg dup 0= if 2drop usage then
    2dup digits? 0= if 2drop bad-arg then
    s>number? 0= if 2drop bad-arg then
    drop dup 1 < if bad-arg then
    to curves
  then
  n 0 bn-limb@ rnd-seed!
  n b1 b2 curves ecm-find to d
  d bn-len@ 0= if ." none" cr else d bn. cr then
  n bn-free d bn-free ;

main
bye
