#! /opt/homebrew/bin/gforth
require ./miller-rabin.fs
require ./random.fs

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

\ parse two decimal numbers, divide, compare both results with the
\ expected decimal strings
: divcheck ( sa su sb sv ra ru qa qu -- )
  { sa su sb sv ra ru qa qu } 0 0 0 0 { a b r q }
  sa su s>bn to a
  sb sv s>bn to b
  a b bn-divmod to q to r
  r ra ru b=
  q qa qu b=
  a bn-free b bn-free r bn-free q bn-free ;

: divucheck ( sa su u rem qa qu -- )
  { sa su u rem qa qu } 0 0 { a q }
  sa su s>bn to a
  u a bn-divmod-u to q
  rem = check
  q qa qu b=
  a bn-free q bn-free ;

: gcdcheck ( sa su sb sv ga gu -- )
  { sa su sb sv ga gu } 0 0 0 { a b g }
  sa su s>bn to a
  sb sv s>bn to b
  a b bn-gcd to g
  g ga gu b=
  a bn-free b bn-free g bn-free ;

\ a = q*b + r and 0 <= r < b for pseudo-random operands
: divprop-check ( n1 n2 -- )
  { n1 n2 } 0 0 0 0 0 { a b r q chk }
  n1 rnd-bn dup to a bn-trim
  n2 rnd-bn dup to b bn-trim
  a b bn-divmod to q to r
  a @ b @ + 2 + bn-alloc to chk
  q b chk bn-mul
  chk r chk bn-add
  chk a bn-cmp 0= check
  r b bn-cmp 0< check
  a bn-free b bn-free r bn-free q bn-free chk bn-free ;

: modcheck ( sa su sn un ra ru -- )
  { sa su sn un ra ru } 0 0 0 { a n r }
  sa su s>bn to a
  sn un s>bn to n
  a n bn-mod to r
  r ra ru b=
  a bn-free n bn-free r bn-free ;

\ xt is one of bn-mulmod / bn-addmod / bn-submod
: binmodcheck ( xt sa su sb sv sn un ra ru -- )
  { xt sa su sb sv sn un ra ru } 0 0 0 0 { a b n r }
  sa su s>bn to a
  sb sv s>bn to b
  sn un s>bn to n
  a b n xt execute to r
  r ra ru b=
  a bn-free b bn-free n bn-free r bn-free ;

: expcheck ( sa su se ue sn un ra ru -- )
  { sa su se ue sn un ra ru } 0 0 0 0 { a e n r }
  sa su s>bn to a
  se ue s>bn to e
  sn un s>bn to n
  a e n bn-modexp to r
  r ra ru b=
  a bn-free e bn-free n bn-free r bn-free ;

: mrcheck ( sa su want -- )
  { sa su want } 0 { n }
  sa su s>bn to n
  n bn-mr-prime? 0<> want 0<> = check
  n bn-free ;

: invcheck ( sa su sn un ra ru -- )
  { sa su sn un ra ru } 0 0 0 { a n x }
  sa su s>bn to a
  sn un s>bn to n
  a n bn-modinv to x
  x ra ru b=
  a bn-free n bn-free x bn-free ;

: rnd-check ( sl su -- )
  { sl su } 0 0 0 0 { l a b r }
  sl su s>bn to l
  777 rnd-seed!
  l bn-random to a
  l bn-random to b
  a bn-len@ 0<> check
  a l bn-cmp 0< check
  b bn-len@ 0<> check
  b l bn-cmp 0< check
  a b bn-cmp 0<> check
  777 rnd-seed!
  l bn-random to r
  a r bn-cmp 0= check
  l bn-free a bn-free b bn-free r bn-free ;

: sqrtcheck ( sa su ra ru -- )
  { sa su ra ru } 0 0 { n r }
  sa su s>bn to n
  n bn-isqrt to r
  r ra ru b=
  n bn-free r bn-free ;

: sqrtprop-check ( L -- )
  { L } 0 0 0 0 0 0 { n r r2 rp rp2 one }
  L rnd-bn dup to n bn-trim
  n bn-isqrt to r
  r @ 2* 2 + bn-alloc to r2
  r r r2 bn-mul
  r2 n bn-cmp 0<= check
  r @ 2 + bn-alloc to rp
  r rp bn-copy
  1 bn-alloc to one
  1 one bn-set-u
  rp one rp bn-add
  rp @ 2* 2 + bn-alloc to rp2
  rp rp rp2 bn-mul
  rp2 n bn-cmp 0> check
  n bn-free r bn-free r2 bn-free rp bn-free rp2 bn-free one bn-free ;

\ Montgomery path must agree with the plain path, and stay below n
: montprop-check ( L -- )
  { L } 0 0 0 0 0 0 { n a e r1 r2 r3 }
  L rnd-bn dup to n bn-trim
  n bn-len@ 0= if 7 n bn-set-u then
  n 0 bn-limb@ 1 or n 0 bn-limb!
  n 0 bn-limb@ 5 mod 0= if
    n 0 bn-limb@ 2 + n 0 bn-limb!
  then
  n bn-random-below to a
  1 bn-alloc to e
  rnd-cell 10000 mod e bn-set-u
  a e n bn-mont-modexp to r1
  a e n bn-modexp-plain to r2
  a e n bn-modexp to r3
  r1 r2 bn-cmp 0= check
  r3 r1 bn-cmp 0= check
  r1 n bn-cmp 0< check
  n bn-free a bn-free e bn-free r1 bn-free r2 bn-free r3 bn-free ;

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

  \ decimal input round-trips
  s" 000123" s>bn dup s" 123" b= bn-free
  s" 354224848179261915075" s>bn dup s" 354224848179261915075" b= bn-free

  \ left shift
  1 a bn-set-u 0 a bn-shl          a s" 1" b=
  123 a bn-set-u 0 a bn-shl        a s" 123" b=
  1 a bn-set-u 30 a bn-shl         a s" 1073741824" b=
  5 a bn-set-u 30 a bn-shl         a s" 5368709120" b=
  999999999 a bn-set-u 1 a bn-shl  a s" 1999999998" b=

  \ division by a cell, u < bn-radix
  s" 1000000000" 7 6 s" 142857142" divucheck
  s" 1000000000000000000000" 7 6 s" 142857142857142857142" divucheck
  s" 123456789" 999999999 123456789 s" 0" divucheck

  \ full division: known values, a < b, a = b, multi-limb divisor
  s" 12" s" 5" s" 2" s" 2" divcheck
  s" 1000000000000000000" s" 1000000007" s" 49" s" 999999993" divcheck
  s" 999999999999999999" s" 123456789" s" 87654402" s" 8100000073" divcheck
  s" 5" s" 123456789012345678" s" 5" s" 0" divcheck
  s" 999999999999999999" s" 999999999999999999" s" 0" s" 1" divcheck
  s" 1000000000000000000000000000000" s" 7" s" 1" s" 142857142857142857142857142857" divcheck

  \ gcd, including zero operands
  s" 1000000000000000000" s" 6" s" 2" gcdcheck
  s" 1071" s" 462" s" 21" gcdcheck
  s" 123456789012345678" s" 0" s" 123456789012345678" gcdcheck
  s" 0" s" 987654321098765432" s" 987654321098765432" gcdcheck

  \ division invariants: a = q*b + r and r < b on random operands
  2 2 divprop-check
  3 7 divprop-check
  40 40 divprop-check
  41 57 divprop-check
  100 100 divprop-check
  129 97 divprop-check

  \ modular arithmetic
  s" 1000000000000000000" s" 1000000007" s" 49" modcheck
  ['] bn-mulmod s" 123456789" s" 987654321" s" 1000000007" s" 259106859" binmodcheck
  ['] bn-addmod s" 999999999" s" 999999999" s" 1000000007" s" 999999991" binmodcheck
  ['] bn-submod s" 5" s" 7" s" 1000000007" s" 1000000005" binmodcheck
  s" 2" s" 1000" s" 1000000007" s" 688423210" expcheck
  s" 2" s" 0" s" 1000000007" s" 1" expcheck
  s" 2" s" 1" s" 1000000007" s" 2" expcheck
  s" 2" s" 10" s" 1000000005" s" 1024" expcheck
  s" 3" s" 12345" s" 1000000008" s" 457313499" expcheck
  s" 7" s" 5" s" 25" s" 7" expcheck

  \ modular inverse
  s" 3" s" 7" s" 5" invcheck
  s" 2" s" 5" s" 3" invcheck
  s" 2" s" 1000000007" s" 500000004" invcheck
  s" 123456789" s" 1000000007" s" 18633540" invcheck
  s" 42" s" 1000000007" s" 23809524" invcheck
  s" 1000000000000000000" s" 1000000007" s" 448979595" invcheck
  s" 999999999" s" 1000000007" s" 875000006" invcheck

  \ seeded random bignums: range, nonzero, deterministic from the seed
  s" 1000000007" rnd-check

  \ integer square root: known values, then r^2 <= n < (r+1)^2
  s" 0" s" 0" sqrtcheck
  s" 1" s" 1" sqrtcheck
  s" 2" s" 1" sqrtcheck
  s" 99" s" 9" sqrtcheck
  s" 100" s" 10" sqrtcheck
  s" 170141183460469231731687303715884105727" s" 13043817825332782212" sqrtcheck
  s" 10000000000000000000200000000000000000001" s" 100000000000000000001" sqrtcheck
  s" 10000000000000000000200000000000000000000" s" 100000000000000000000" sqrtcheck
  s" 10000000000000000000000000000000000000000" s" 100000000000000000000" sqrtcheck
  s" 10000000000000000000000000000000000000001" s" 100000000000000000000" sqrtcheck
  1 sqrtprop-check
  2 sqrtprop-check
  3 sqrtprop-check
  10 sqrtprop-check
  25 sqrtprop-check
  60 sqrtprop-check

  \ Montgomery vs plain on random odd moduli not divisible by 5
  1 montprop-check
  2 montprop-check
  3 montprop-check
  5 montprop-check
  9 montprop-check
  15 montprop-check
  25 montprop-check
  40 montprop-check

  \ Miller-Rabin, including Carmichael numbers
  s" 0" 0 mrcheck
  s" 1" 0 mrcheck
  s" 2" -1 mrcheck
  s" 3" -1 mrcheck
  s" 4" 0 mrcheck
  s" 9" 0 mrcheck
  s" 25" 0 mrcheck
  s" 97" -1 mrcheck
  s" 561" 0 mrcheck
  s" 1105" 0 mrcheck
  s" 1729" 0 mrcheck
  s" 41041" 0 mrcheck
  s" 147573952589676412927" 0 mrcheck
  s" 170141183460469231731687303715884105727" -1 mrcheck

  a bn-free  b bn-free  r bn-free

  failures @ 0= if
    checks @ . ." checks ok" cr
    0 (bye)
  else
    failures @ . ." failed of " checks @ . ." checks" cr
    1 (bye)
  then ;

tests
