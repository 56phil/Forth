#! /opt/homebrew/bin/gforth
require ./miller-rabin.fs
require ./random.fs

\ rsa — generate an RSA key of BITS bits and round-trip MESSAGE.
\ Usage: rsa BITS MESSAGE
\
\ Demo only: no padding, the private exponent is printed, and the seed
\ comes from the clock.  Never use this for real secrecy.

65537 constant rsa-e

: rsa-digits ( bits -- digits )
  150515 * 999999 + 1000000 / ;

\ 10^u as a fresh bignum
: pow10 ( u -- bn )
  { u } 0 { p }
  u 1+ allocate throw to p
  p u 1+ [char] 0 fill
  [char] 1 p c!
  p u 1+ s>bn
  p free throw ;

\ x-1 as a fresh bignum
: dec-bn ( x -- x-1 )
  { x } 0 0 { one r }
  x @ bn-alloc to r
  x r bn-copy
  1 bn-alloc to one
  1 one bn-set-u
  r one r bn-sub
  one bn-free
  r ;

\ an odd candidate with exactly d decimal digits
: random-candidate ( d -- c )
  { d } 0 0 0 0 0 { base range r c one }
  d 1- pow10 to base
  base @ 1 + bn-alloc to range
  9 base range bn-mul-cell
  range bn-random-below to r
  base @ r @ max 1 + bn-alloc to c
  base r c bn-add
  c 0 bn-limb@ 1 and 0= if
    1 bn-alloc to one
    1 one bn-set-u
    c one c bn-add
    one bn-free
  then
  base bn-free range bn-free r bn-free
  c ;

: random-prime ( d -- p )
  { d } 0 { p }
  begin
    d random-candidate to p
    p bn-mr-prime? if p exit then
    p bn-free
  again ;

: rsa-e-bn ( -- e )
  2 bn-alloc dup rsa-e swap bn-set-u ;

\ n and the private exponent d; e is rsa-e
: rsa-key ( bits -- n d )
  { bits } 0 0 0 0 0 0 0 0 0 0 0
  { digs p q n phi p1 q1 e d g }
  bits rsa-digits to digs
  rsa-e-bn to e
  digs random-prime to p
  p dec-bn to p1
  p1 @ 2* 2 + bn-alloc to phi
  begin
    digs random-prime to q
    p q bn-cmp 0<> if
      q dec-bn to q1
      p1 q1 phi bn-mul
      e phi bn-gcd to g
      g bn-one? if
        g bn-free 1
      else
        g bn-free q bn-free q1 bn-free 0
      then
    else
      q bn-free 0
    then
  until
  p @ q @ + 1 + bn-alloc to n
  p q n bn-mul
  e phi bn-modinv to d
  e bn-free p bn-free q bn-free p1 bn-free q1 bn-free
  phi bn-free
  n d ;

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
  s" usage: rsa BITS MESSAGE" stderr write-line drop
  2 (bye) ;

: bits-error ( -- )
  s" rsa: BITS must be an integer >= 32" stderr write-line drop
  2 (bye) ;

: msg-error ( -- )
  s" rsa: MESSAGE must be a non-negative integer" stderr write-line drop
  2 (bye) ;

: too-big ( -- )
  s" rsa: MESSAGE must be less than the modulus" stderr write-line drop
  2 (bye) ;

: main ( -- )
  { bits m n d c dec e }
  0 0 0 0 0 0 0
  next-arg
  dup 0= if 2drop usage then
  2dup digits? 0= if 2drop bits-error then
  s>number? 0= if 2drop bits-error then
  drop
  dup 32 < if drop bits-error then
  to bits
  next-arg
  dup 0= if 2drop usage then
  2dup digits? 0= if 2drop msg-error then
  s>bn to m
  time&date drop drop drop
  3600 * swap 60 * + +
  rnd-seed!
  bits rsa-key to d to n
  m n bn-cmp 0< 0= if too-big then
  rsa-e-bn to e
  m e n bn-modexp to c
  c d n bn-modexp to dec
  ." bits = " bits 0 .r cr
  ." e = " e bn. cr
  ." n = " n bn. cr
  ." d = " d bn. cr
  ." message = " m bn. cr
  ." ciphertext = " c bn. cr
  ." decrypted = " dec bn. cr
  dec m bn-cmp 0= if
    ." ok" cr
  else
    ." mismatch" cr
    1 (bye)
  then
  e bn-free m bn-free n bn-free d bn-free c bn-free dec bn-free ;

main
bye
