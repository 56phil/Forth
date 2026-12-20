#! /opt/homebrew/bin/gforth
require ./miller-rabin.fs
require ./random.fs

\ factor — print the prime factorization of a decimal integer >= 2.
\ Usage: factor N
\
\ Trial division by every prime below 100000, then a bounded Fermat
\ split (close factors) or Floyd rho with a batched gcd, recursing
\ while the cofactor is composite per bn-mr-prime?.  Factors are sorted
\ and grouped.

100000 constant trial-limit
1000 constant fermat-limit
4096 constant max-factors

create facs max-factors cells allot
variable nfacs 0 nfacs !

\ takes ownership of x
: add-factor ( x -- )
  nfacs @ max-factors >= if
    s" factor: too many prime factors" stderr write-line drop 3 (bye)
  then
  facs nfacs @ cells + !
  nfacs @ 1+ nfacs ! ;

: add-small-factor ( p -- )
  { p } 0 { x }
  1 bn-alloc to x
  p x bn-set-u
  x add-factor ;

\ divide p out of m as often as possible, adding a factor each time
: strip-prime ( m p -- m )
  { m p } 0 { q }
  begin
    p m bn-divmod-u to q
    dup 0= if
      drop
      m bn-free q to m
      p add-small-factor
    else
      drop
      q bn-free
      m exit
    then
  again ;

\ m = n with every prime factor below trial-limit removed
: trial-divide ( n -- m )
  { n } 0 0 { m flags }
  n @ 1+ bn-alloc to m
  n m bn-copy
  trial-limit 1+ allocate throw to flags
  flags trial-limit 1+ 1 fill
  0 flags c!
  0 flags 1+ c!
  2
  begin dup dup * trial-limit <= while
    dup flags + c@ if
      dup dup *
      begin dup trial-limit <= while
        dup flags + 0 swap c!
        over +
      repeat
      drop
    then
    1+
  repeat
  drop
  2
  begin dup trial-limit <= while
    dup flags + c@ if
      m over strip-prime to m
    then
    1+
  repeat
  drop
  flags free throw
  m ;

\ z' = z^2 + c mod n, fresh; z stays owned by the caller
: rho-step ( z c n -- z' )
  { z c n } 0 0 { t u }
  z z n bn-mulmod to t
  t c n bn-addmod to u
  t bn-free
  u ;

\ one rho attempt; returns a proper divisor, or a zero-length block
\ on failure (cycle collapsed or gcd hit n)
: rho-attempt ( n -- d )
  { n } 0 0 0 0 0 0 0 0 0 { c x y q t diff g i found }
  n bn-random to c
  n bn-random to x
  x @ bn-alloc to y
  x y bn-copy
  1 bn-alloc to q
  1 q bn-set-u
  0 to i
  0 to found
  begin
    x c n rho-step to t   x bn-free  t to x
    y c n rho-step to t   y bn-free  t to y
    y c n rho-step to t   y bn-free  t to y
    x y bn-cmp 0< if
      x @ y @ max bn-alloc to diff
      y x diff bn-sub
    else
      x @ y @ max bn-alloc to diff
      x y diff bn-sub
    then
    diff q n bn-mulmod to t
    q bn-free  t to q
    diff bn-free
    i 1+ to i
    i 128 mod 0= if
      q n bn-gcd to g
      g bn-one? if
        g bn-free
      else
        g n bn-cmp 0= if
          g bn-free c bn-free x bn-free y bn-free q bn-free
          0 bn-alloc exit
        then
        1 to found
      then
    then
    found
  until
  c bn-free x bn-free y bn-free q bn-free
  g ;

: rho-factor ( n -- d )
  { n } 0 0 { d tries }
  begin
    n rho-attempt to d
    d bn-len@ 0<> if d exit then
    d bn-free
    tries 1+ to tries
    tries 20 > if
      s" factor: rho failed to split the cofactor" stderr write-line drop 3 (bye)
    then
  again ;

\ a Fermat split of odd composite n, or a zero-length block when no
\ factor appears within fermat-limit steps (close factors split fast)
: fermat-factor ( n -- d )
  { n } 0 0 0 0 0 0 0 { a b b2 t d one i }
  1 bn-alloc to one
  1 one bn-set-u
  n bn-isqrt to a
  a @ 2* 2 + bn-alloc to t
  a a t bn-mul
  t n bn-cmp 0< if
    a @ 1 + bn-alloc to d
    a one d bn-add
    a bn-free d to a
  then
  t bn-free
  0 to i
  begin
    i fermat-limit <
  while
    a @ 2* 2 + bn-alloc to b2
    a a b2 bn-mul
    b2 n b2 bn-sub
    b2 bn-isqrt to b
    b @ 2* 2 + bn-alloc to t
    b b t bn-mul
    t b2 bn-cmp 0= if
      a @ 1 + bn-alloc to d
      a b d bn-sub
      t bn-free  b bn-free  b2 bn-free
      a bn-free  one bn-free
      d exit
    then
    b bn-free  t bn-free  b2 bn-free
    a @ 1 + bn-alloc to t
    a one t bn-add
    a bn-free  t to a
    i 1+ to i
  repeat
  a bn-free  one bn-free
  0 bn-alloc ;

: find-factor ( n -- d )
  { n } 0 { d }
  n fermat-factor to d
  d bn-len@ 0<> if d exit then
  d bn-free
  n rho-factor ;

\ consumes n; appends its prime factors (with multiplicity) to the table
: factor-into ( n -- )
  { n } 0 0 0 { d q r }
  n bn-one? if n bn-free exit then
  n bn-mr-prime? if n add-factor exit then
  n find-factor to d
  n d bn-divmod to q to r
  r bn-free
  n bn-free
  d recurse
  q recurse ;

: swap-factors ( i -- )
  { k } 0 0 { a b }
  facs k cells + to a
  facs k 1+ cells + to b
  a @ b @ bn-cmp 0> if
    a @ b @ a ! b !
  then ;

: sort-factors ( -- )
  nfacs @ 1- 0 ?do
    nfacs @ 1- i - 0 ?do
      i swap-factors
    loop
  loop ;

variable firstf

: .factor ( b e -- )
  { b e } firstf @ 0= if ."  * " then 0 firstf !
  b bn.
  e 1 > if [char] ^ emit e 0 .r then ;

: print-factors ( n -- )
  { n } 0 0 { cur e }
  n bn.
  ."  = "
  1 firstf !
  facs 0 cells + @ to cur
  1 to e
  nfacs @ 1 ?do
    facs i cells + @  cur bn-cmp 0= if
      e 1+ to e
    else
      cur e .factor
      facs i cells + @ to cur
      1 to e
    then
  loop
  cur e .factor
  cr ;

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
  s" usage: factor N" stderr write-line drop
  2 (bye) ;

: main ( -- )
  0 0 { n m }
  next-arg
  dup 0= if 2drop usage then
  2dup digits? 0= if
    s" factor: N must be an integer >= 2" stderr write-line drop
    2 (bye)
  then
  s>bn to n
  n bn-len@ 0= n bn-one? or if
    s" factor: N must be an integer >= 2" stderr write-line drop
    2 (bye)
  then
  n 0 bn-limb@ rnd-seed!
  n trial-divide to m
  m factor-into
  sort-factors
  n print-factors
  n bn-free ;

main
bye
