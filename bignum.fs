\ bignum.fs — arbitrary-precision unsigned integers for gforth.
\
\ A bignum is the address of a heap block: { len, cap, limbs... }.
\ Limbs are little-endian base 10^9 in the cells after the header.
\ len is 0 for the value zero (canonical: no leading zero limbs).
\
\ Value words (caller owns the blocks):
\   n bn-alloc ( -- bn )     bn bn-free ( -- )
\   u bn-set-u ( bn -- )     src bn-copy ( dst -- )
\   bn bn-zero ( -- )
\   a b r bn-add ( -- )      a b r bn-sub ( -- )   a b bn-cmp ( -- n )
\   a b r bn-mul ( -- )      bn dst bn>string ( -- u )   bn bn.
\   s bn-shl ( -- )
\   u bn bn-divmod-u ( -- rem quot )   a b bn-divmod ( -- rem quot )
\   a b bn-gcd ( -- g )      addr u s>bn ( -- bn )
\
\ bn-add/bn-sub require r's cap >= max(len a, len b) + 1, respectively
\ >= len a.  r may alias a or b.  bn-sub requires a >= b.
\ bn-mul requires r distinct from a and b, cap >= len a + len b.
\ bn-set-u needs cap for the limbs of u (at most 3 for a 64-bit cell).
\ bn>string needs dst to hold len*9 bytes (1 byte for zero).
\ bn-shl shifts in place by s bits (s <= 30); cap >= len + 2 required.
\ bn-divmod-u needs u < bn-radix; it allocates quot.
\ bn-divmod allocates rem and quot (caller frees both); b must be > 0.
\ bn-gcd allocates g (caller frees).  s>bn parses u decimal digits
\ (assumes 0..9) into a fresh bignum.
\
\ Printing uses a 3-digit table for interior limbs; only the top limb
\ pays a division loop.

1000000000 constant bn-radix
2 constant bn-hdr

: bn-limbs ( bn -- addr ) 2 cells + ;
: bn-len@ ( bn -- u ) @ ;
: bn-len! ( u bn -- ) ! ;
: bn-cap@ ( bn -- u ) cell+ @ ;
: bn-limb@ ( bn i -- u ) swap bn-limbs swap cells + @ ;
: bn-limb! ( u bn i -- ) swap bn-limbs swap cells + ! ;
: bn-one? ( bn -- flag )
  { x } x @ 1 = if x 0 bn-limb@ 1 = else 0 then ;

: bn-alloc ( cap -- bn )
  { cap } 0 { bn }
  cap bn-hdr + cells allocate throw to bn
  cap bn cell+ !
  0 bn !
  bn ;

: bn-free ( bn -- ) free throw ;

: bn-zero ( bn -- ) 0 swap ! ;

: bn-set-u ( u bn -- )
  { u bn } 0 { k }
  0 to k
  begin u 0<> while
    u bn-radix mod bn k bn-limb!
    u bn-radix / to u
    k 1+ to k
  repeat
  k bn bn-len! ;

: bn-copy ( src dst -- )
  { src dst }
  src @ dup dst !
  cells src bn-limbs swap dst bn-limbs swap move ;

: bn-add ( a b r -- )
  { a b r } 0 0 { n carry }
  a bn-len@ b bn-len@ max to n
  0 to carry
  n 0 ?do
    carry
    i a bn-len@ < if a i bn-limb@ + then
    i b bn-len@ < if b i bn-limb@ + then
    dup bn-radix >= if
      bn-radix - 1 to carry
    else
      0 to carry
    then
    r i bn-limb!
  loop
  carry if
    carry r n bn-limb!
    n 1+ to n
  then
  n r bn-len! ;

: bn-trim ( bn -- )
  { bn } 0 { n }
  bn bn-len@ to n
  begin n 0> if bn n 1- bn-limb@ 0= else 0 then while
    n 1- to n
  repeat
  n bn bn-len! ;

: bn-sub ( a b r -- )
  { a b r } 0 0 { n borrow }
  a bn-len@ to n
  0 to borrow
  n 0 ?do
    a i bn-limb@
    i b bn-len@ < if b i bn-limb@ - then
    borrow -
    dup 0< if bn-radix + 1 to borrow else 0 to borrow then
    r i bn-limb!
  loop
  n r bn-len!
  r bn-trim ;

: bn-cmp ( a b -- n )
  { a b } 0 0 0 0 { la lb res j }
  a bn-len@ to la
  b bn-len@ to lb
  la lb <> if
    la lb < if -1 else 1 then
  else
    0 to res
    la 0 ?do
      res 0= if
        la 1- i - to j
        a j bn-limb@ b j bn-limb@
        2dup = if
          2drop
        else
          < if -1 else 1 then to res
        then
      then
    loop
    res
  then ;

\ multiplication below this many limbs uses the schoolbook loop; at or
\ above it, the Karatsuba split.  Measured crossover: see README.
32 value bn-kara-threshold

: bn-mul-school ( a b r -- )
  { a b r } 0 0 0 { la lb carry }
  a bn-len@ to la
  b bn-len@ to lb
  la lb + 0 ?do 0 r i bn-limb! loop
  la 0 ?do
    0 to carry
    lb 0 ?do
      a j bn-limb@ b i bn-limb@ *
      r j i + bn-limb@ +
      carry +
      dup bn-radix mod  r j i + bn-limb!
      bn-radix / to carry
    loop
    carry r i lb + bn-limb!
  loop
  la lb + r bn-len!
  r bn-trim ;

: bn-low ( src m dst -- )
  { src m dst }
  m src bn-len@ min to m
  m dst !
  src bn-limbs dst bn-limbs m cells move ;

: bn-high ( src m dst -- )
  { src m dst } 0 { n }
  src bn-len@ m - to n
  n 0> if
    n dst !
    src bn-limbs m cells + dst bn-limbs n cells move
  else
    0 dst !
  then ;

\ dst[off..] += a, in place; dst must have room for off + len a (+ carry)
: bn-add-at ( a dst off -- )
  { a dst off } 0 0 { n carry }
  a bn-len@ to n
  0 to carry
  n 0 ?do
    carry a i bn-limb@ +
    dst off i + bn-limb@ +
    dup bn-radix >= if bn-radix - 1 to carry else 0 to carry then
    dst off i + bn-limb!
  loop
  begin carry while
    dst off n + bn-limb@ carry +
    dup bn-radix >= if bn-radix - 1 to carry else 0 to carry then
    dst off n + bn-limb!
    n 1+ to n
  repeat
  dst bn-len@ off n + max dst bn-len! ;

\ r must be distinct from a and b and have cap >= len a + len b.
: bn-mul ( a b r -- )
  { a b r } 0 0 0 0 0 0 0 0 0 0 0 0
  { la lb m a0 a1 b0 b1 sa sb z0 z1 z2 }
  a bn-len@ to la
  b bn-len@ to lb
  la lb min bn-kara-threshold < if
    a b r bn-mul-school
  else
    la lb min 2/ to m
    m bn-alloc to a0
    la m - 1+ bn-alloc to a1
    m bn-alloc to b0
    lb m - 1+ bn-alloc to b1
    a m a0 bn-low
    a m a1 bn-high
    b m b0 bn-low
    b m b1 bn-high
    2 m * 1+ bn-alloc to z0
    la m - lb m - + 1+ bn-alloc to z2
    la lb + 2 + bn-alloc to z1
    la 1+ bn-alloc to sa
    lb 1+ bn-alloc to sb
    a0 b0 z0 recurse
    a1 b1 z2 recurse
    a0 a1 sa bn-add
    b0 b1 sb bn-add
    sa sb z1 recurse
    z1 z0 z1 bn-sub
    z1 z2 z1 bn-sub
    0 r bn-len!
    r bn-limbs la lb + cells erase
    z0 r 0 bn-add-at
    z1 r m bn-add-at
    z2 r 2 m * bn-add-at
    r bn-trim
    a0 bn-free  a1 bn-free  b0 bn-free  b1 bn-free
    sa bn-free  sb bn-free
    z0 bn-free  z1 bn-free  z2 bn-free
  then ;

\ three-character decimal forms of 0..999, built once at load time
create dig3 3000 allot
: build-dig3 ( -- )
  1000 0 ?do
    i s>d <# 3 0 ?do # loop #>
    dig3 i 3 * + swap move
  loop ;
build-dig3

: >top ( u dst -- dst' )
  { u dst } 0 0 { addr n }
  u s>d <# #s #> to n to addr
  addr dst n move
  dst n + ;

: >limb9 ( u dst -- dst' )
  { u dst }
  u 1000000 / 3 * dig3 + dst 3 move
  u 1000 / 1000 mod 3 * dig3 + dst 3 + 3 move
  u 1000 mod 3 * dig3 + dst 6 + 3 move
  dst 9 + ;

: bn>string ( bn dst -- u )
  { bn dst } 0 0 { cur i }
  bn bn-len@ 0= if
    [char] 0 dst c!
    1
  else
    dst to cur
    bn bn-len@ 1- to i
    bn i bn-limb@ cur >top to cur
    begin i 0> while
      i 1- to i
      bn i bn-limb@ cur >limb9 to cur
    repeat
    cur dst -
  then ;

: bn. ( bn -- )
  { bn } 0 0 { buf u }
  bn bn-len@ 9 * 1+ allocate throw to buf
  bn buf bn>string to u
  buf u type
  buf free throw ;

\ In-place left shift by s bits, s <= 30.  cap >= len + 2 required.
: bn-shl ( s bn -- )
  { s bn } 0 0 0 0 { sh c pos t }
  1 s lshift to sh
  0 to c
  bn bn-len@ 0 ?do
    bn i bn-limb@ sh * c + to t
    t bn-radix / to c
    t bn-radix mod bn i bn-limb!
  loop
  bn bn-len@ to pos
  begin c 0<> while
    c bn-radix mod bn pos bn-limb!
    c bn-radix / to c
    pos 1+ to pos
  repeat
  pos bn bn-len! ;

\ Divide bn by u < bn-radix, most significant limb first.  rem is the
\ cell remainder; quot is a fresh bignum the caller frees.
: bn-divmod-u ( u bn -- rem quot )
  { u bn } 0 0 0 0 { cur j la q }
  bn bn-len@ to la
  la bn-alloc to q
  0 to cur
  la 1- to j
  begin
    j 0>=
  while
    cur bn-radix * bn j bn-limb@ + to cur
    cur u / q j bn-limb!
    cur u mod to cur
    j 1- to j
  repeat
  la q bn-len!
  q bn-trim
  cur q ;
\ r = u * bn, u < bn-radix.  r cap >= len bn + 1.  Result trimmed.
: bn-mul-cell ( u bn r -- )
  { u bn r } 0 0 0 { c k t }
  0 to c
  bn bn-len@ 0 ?do
    bn i bn-limb@ u * c + to t
    t bn-radix mod r i bn-limb!
    t bn-radix / to c
  loop
  bn bn-len@ to k
  c 0<> if
    c r k bn-limb!
    k 1+ r bn-len!
  else
    k r bn-len!
  then
  r bn-trim ;

\ Schoolbook long division, most significant limb first.  Divisor and
\ dividend are normalized by d = floor(radix/(b_top+1)) (Knuth D1), the
\ quotient digit is estimated from the top two limbs of the running
\ remainder and corrected (few steps, Knuth D3), and the remainder is
\ divided back by d at the end.  Allocates rem and quot; the caller
\ frees both.  b must be > 0.
: bn-divmod ( a b -- rem quot )
  { a b } 0 0 0 0 0 0 0 0 0 0 0 0 0 0 0
  { la lb lu ua vb r q t rem j s top top2 qhat d }
  b bn-len@ 0= if
    s" bn-divmod: division by zero" stderr write-line drop
    1 throw
  then
  a bn-len@ to la
  b bn-len@ to lb
  la lb < if
    la bn-alloc to q
    la bn-alloc to r
    a r bn-copy
    r q exit
  then
  la lb = if a b bn-cmp 0< if
        la bn-alloc to q
        la bn-alloc to r
        a r bn-copy
        r q exit
      then
  then
  b lb 1- bn-limb@ 1+ bn-radix swap / to d
  la 2 + bn-alloc to ua
  d a ua bn-mul-cell
  lb 1 + bn-alloc to vb
  d b vb bn-mul-cell
  lb 1 + bn-alloc to r
  lb 2 + bn-alloc to t
  ua bn-len@ to lu
  lu bn-alloc to q
  lu q bn-len!
  0 r bn-len!
  lu 1- to j
  begin j 0>= while
    r bn-len@ 0<> if
      r bn-len@ 1- to s
      begin s 0>= while
        r s bn-limb@ r s 1+ bn-limb!
        s 1- to s
      repeat
      r bn-len@ 1+ r bn-len!
    then
    ua j bn-limb@ r 0 bn-limb!
    r bn-len@ 0= if
      ua j bn-limb@ 0<> if 1 r bn-len! then
    then
    r vb bn-cmp 0< if 0 to qhat else
      r bn-len@ lb > if r lb bn-limb@ else 0 then to top
      r bn-len@ lb 1- > if r lb 1- bn-limb@ else 0 then to top2
      top bn-radix * top2 + vb lb 1- bn-limb@ / to qhat
      qhat bn-radix >= if bn-radix 1- to qhat then
    then
    begin
      qhat vb t bn-mul-cell
      t r bn-cmp 0>
    while
      qhat 1- to qhat
    repeat
    r t r bn-sub
    qhat q j bn-limb!
    j 1- to j
  repeat
  q bn-trim
  d r bn-divmod-u to rem drop
  ua bn-free  vb bn-free  r bn-free  t bn-free
  rem q ;

\ Floor integer square root, Newton's method from B^ceil(len/2) (an
\ upper bound).  Allocates r; the caller frees it.
: bn-isqrt ( n -- r )
  { n } 0 0 0 0 0 0 { x y q rem t k }
  n bn-len@ 0= if 0 bn-alloc exit then
  n bn-len@ 1+ 2/ to k
  k 1+ bn-alloc to x
  1 x k bn-limb!
  k 1+ x bn-len!
  begin
    n x bn-divmod to q to rem
    rem bn-free
    x @ q @ max 1 + bn-alloc to t
    x q t bn-add
    2 t bn-divmod-u to y drop
    t bn-free  q bn-free
    y x bn-cmp 0>= if
      y bn-free
      x exit
    then
    x bn-free  y to x
  again ;

\ Euclidean greatest common divisor.  Allocates g; the caller frees.
: bn-gcd ( a b -- g )
  { a b } 0 0 0 0 { g h r q }
  a bn-len@ bn-alloc to g
  a g bn-copy
  b bn-len@ 0= if
    g
  else
    b bn-len@ bn-alloc to h
    b h bn-copy
    begin
      h bn-len@ 0<>
    while
      g h bn-divmod to q to r
      q bn-free
      g bn-free
      h to g
      r to h
    repeat
    r bn-free
    g
  then ;

\ Parse u decimal digits (assumes each in 0..9) into a fresh bignum.
: s>bn ( addr u -- bn )
  { a u } 0 0 0 0 0 0 0 { bn k c cv rbn cbn t }
  u 8 + 9 / 2 + bn-alloc to bn
  bn bn-zero
  2 bn-alloc to rbn
  1000000000 rbn bn-set-u
  1 bn-alloc to cbn
  0 to k
  begin
    u k >
  while
    k 0= if
      u 9 mod 0= if 9 else u 9 mod then
    else
      9
    then
    to c
    0 to cv
    c 0 ?do
      cv 10 * k a + c@ [char] 0 - + to cv
      k 1+ to k
    loop
    cv cbn bn-set-u
    bn bn-len@ 2 + bn-alloc to t
    bn rbn t bn-mul
    t cbn bn bn-add
    t bn-free
  repeat
  rbn bn-free cbn bn-free
  bn ;
