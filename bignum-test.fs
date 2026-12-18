#! /opt/homebrew/bin/gforth
require ./bignum.fs

\ bignum-test.fs — assertions for bignum.fs arithmetic and formatting.
\ Exit status 0 on success, 1 on any failure.

variable checks 0 checks !
variable failures 0 failures !

create out 4096 allot

: check ( flag -- )
  1 checks +!
  0= if ." check " checks @ . ." failed" cr 1 failures +! then ;

: b= ( bn addr u -- )
  0 { bn a u v }
  bn out bn>string to v
  v u <> if
    ." test " checks @ 1+ . ." length mismatch: expected " u . ." got " v . cr
    1 failures +!
  else
    out v a u compare 0<> if
      ." test " checks @ 1+ . ." expected " a u type ." got " out v type cr
      1 failures +!
    then
  then
  1 checks +! ;

\ deterministic pseudo-random limbs for school-vs-Karatsuba equivalence
variable seed 12345 seed !

: rnd ( -- u )
  seed @ 1103515245 * 12345 + dup seed ! 1000000000 mod ;

: rnd-bn ( n -- bn )
  { n } 0 { bn }
  n bn-alloc to bn
  n 0 ?do rnd bn i bn-limb! loop
  n bn bn-len! bn ;

: mul-same? ( n1 n2 -- flag )
  { n1 n2 } 0 0 0 0 { a b r1 r2 }
  n1 rnd-bn to a
  n2 rnd-bn to b
  n1 n2 + bn-alloc to r1
  n1 n2 + bn-alloc to r2
  1000000 to bn-kara-threshold
  a b r1 bn-mul
  2 to bn-kara-threshold
  a b r2 bn-mul
  r1 r2 bn-cmp 0=
  a bn-free  b bn-free  r1 bn-free  r2 bn-free
  32 to bn-kara-threshold ;

: tests ( -- )
  24 bn-alloc 24 bn-alloc 24 bn-alloc { a b r }

  \ formatting: zero, one, limb boundaries, zero-padded interior limbs
  a bn-zero                              a s" 0" b=
  1 a bn-set-u                           a s" 1" b=
  999999999 a bn-set-u                   a s" 999999999" b=
  1000000000 a bn-set-u                  a s" 1000000000" b=
  123456789012345678 a bn-set-u          a s" 123456789012345678" b=
  5 a bn-set-u 0 a bn-set-u              a s" 0" b=

  \ addition: carry into a new limb, carry chain, zero operands
  999999999 a bn-set-u  1 b bn-set-u
  a b r bn-add                           r s" 1000000000" b=
  999999999 a bn-set-u  999999999 b bn-set-u
  a b r bn-add                           r s" 1999999998" b=
  999999999999999999 a bn-set-u  1 b bn-set-u
  a b r bn-add                           r s" 1000000000000000000" b=
  999999999999999999 a bn-set-u  1000000000000000000 b bn-set-u
  a b r bn-add                           r s" 1999999999999999999" b=
  0 a bn-set-u  0 b bn-set-u
  a b r bn-add                           r s" 0" b=

  \ addition with the result aliasing an operand
  999999999 a bn-set-u  1 b bn-set-u
  a b a bn-add                           a s" 1000000000" b=

  \ subtraction: borrow, equal operands, no borrow
  1000000000000000000 a bn-set-u  1 b bn-set-u
  a b r bn-sub                           r s" 999999999999999999" b=
  1000000000000000000 a bn-set-u  1000000000000000000 b bn-set-u
  a b r bn-sub                           r s" 0" b=
  1000000000 a bn-set-u  999999999 b bn-set-u
  a b r bn-sub                           r s" 1" b=
  1000000000000000000 a bn-set-u  1 b bn-set-u
  a b a bn-sub                           a s" 999999999999999999" b=

  \ comparison: by length, then by the top differing limb
  1 a bn-set-u  1000000000000000000 b bn-set-u   a b bn-cmp -1 check
  1000000000000000000 a bn-set-u  1 b bn-set-u   a b bn-cmp  1 check
  1 a bn-set-u  1 b bn-set-u                     a b bn-cmp  0= check
  123456789012345678 a bn-set-u  123456789012345677 b bn-set-u
  a b bn-cmp  1 check
  200000000000000000 a bn-set-u  199999999999999999 b bn-set-u
  a b bn-cmp  1 check

  \ multiplication: zero, identity, radix-boundary squares
  0 a bn-set-u  123456789012345678 b bn-set-u
  a b r bn-mul                           r s" 0" b=
  123456789 a bn-set-u  1 b bn-set-u
  a b r bn-mul                           r s" 123456789" b=
  999999999 a bn-set-u  999999999 b bn-set-u
  a b r bn-mul                           r s" 999999998000000001" b=
  4294967296 a bn-set-u  4294967296 b bn-set-u
  a b r bn-mul                           r s" 18446744073709551616" b=
  123456789012345678 a bn-set-u  1 b bn-set-u
  a b r bn-mul                           r s" 123456789012345678" b=

  \ 100! against a known decimal
  1 a bn-set-u
  101 2 ?do
    i b bn-set-u
    a b r bn-mul
    r a bn-copy
  loop
  a s" 93326215443944152681699238856266700490715968264381621468592963895217599993229915608941463976156518286253697920827223758251185210916864000000000000000000000000" b=

  \ Karatsuba must agree with schoolbook across sizes and imbalances
  2 2 mul-same? check
  3 7 mul-same? check
  3 256 mul-same? check
  40 40 mul-same? check
  41 57 mul-same? check
  80 64 mul-same? check
  100 100 mul-same? check
  129 97 mul-same? check

  \ F(100), accumulated through the public add/copy interface
  0 a bn-set-u  1 b bn-set-u
  100 0 ?do
    a b r bn-add
    b a bn-copy
    r b bn-copy
  loop
  a s" 354224848179261915075" b=

  a bn-free  b bn-free  r bn-free

  failures @ 0= if
    checks @ . ." checks ok" cr
    0 (bye)
  else
    failures @ . ." failed of " checks @ . ." checks" cr
    1 (bye)
  then ;

tests
