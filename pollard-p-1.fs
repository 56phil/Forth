#! /opt/homebrew/bin/gforth
require ./bignum.fs
require ./modarith.fs

\ pollard-p-1.fs - Pollard's p-1 factorization method.
\
\ Finds a non-trivial factor of N if N has a prime factor p where
\ p-1 is B1-smooth (all prime factors of p-1 are <= B1).
\
\ Algorithm: compute a^M mod N where M = lcm(1,2,...,B1), then
\ g = gcd(a^M - 1, N). If p-1 divides M, then a^M = 1 (mod p)
\ by Fermat's little theorem, so gcd reveals p.
\
\ Usage: pollard-p-1 N [B1]
\   B1 = smoothness bound (default 10000)

\ Check if a character is a decimal digit
: dec-digit? ( c -- flag )
  dup [char] 0 >= swap [char] 9 <= and ;

\ Check if all characters are decimal digits
: digits? ( a u -- flag )
  { a u } u 0= if 0 exit then
  1 { ok }
  u 0 ?do
    a i + c@ dec-digit? 0= if 0 to ok leave then
  loop
  ok ;

\ Compute lcm(1..limit) by repeatedly multiplying by each integer
: lcm-to ( limit -- lcm )
  { limit } 0 0 0 { result q temp }
  
  \ Start with result = 1
  1 bn-alloc to result
  1 result bn-set-u
  
  \ For each q from 2 to limit, multiply result by q
  2 to q
  begin
    q limit <=
  while
    \ result = result * q
    \ Since q is a cell, we need to use bn-mul-cell
    result @ 1+ bn-alloc to temp
    q result temp bn-mul-cell
    temp result bn-copy
    result bn-free
    temp bn-free
    
    q 1+ to q
  repeat
  
  result ;

\ Pollard p-1: returns a proper factor, or zero-length block if none found
: p-1-factor ( n b1 -- d )
  { n b1 } 0 0 0 0 0 { lcm result g one base }
  
  \ Compute M = lcm(1..b1)
  b1 lcm-to to lcm
  
  \ Compute result = 2^M mod n
  \ First convert 2 to a bignum
  1 bn-alloc to base
  2 base bn-set-u
  base lcm n bn-modexp-plain to result
  base bn-free
  \ Compute g = gcd(result - 1, n)
  \ Create result - 1 as a new bignum
  result @ bn-alloc to g
  result g bn-copy
  \ Subtract 1
  1 bn-alloc to one
  1 one bn-set-u
  one g g bn-sub
  one bn-free
  
  \ Compute gcd(g, n)
  g n g bn-gcd to g
  
  result bn-free
  lcm bn-free
  
  \ Check if g is a proper factor (1 < g < n)
  g bn-one? if
    g bn-free
    0 bn-alloc
  else
    g n bn-cmp 0= if
      g bn-free
      0 bn-alloc
    else
      g
    then
  then ;

: main ( -- )
  { b1 } 0 0 0 { n d }
  
  \ Parse N
  next-arg
  dup 0= if
    s" usage: pollard-p-1 N [B1]" stderr write-line drop
    2 (bye)
  then
  
  2dup digits? 0= if
    s" pollard-p-1: N must be an integer >= 2" stderr write-line drop
    2 (bye)
  then
  s>bn to n
  n bn-len@ 0= n bn-one? or if
    s" pollard-p-1: N must be an integer >= 2" stderr write-line drop
    2 (bye)
  then
  
  \ Parse B1 (default 10000)
  next-arg
  dup 0= if
    10000 to b1
  else
    s>number? 0= if
      s" pollard-p-1: B1 must be an integer" stderr write-line drop
      2 (bye)
    then
    dup 0< if
      s" pollard-p-1: B1 must be positive" stderr write-line drop
      2 (bye)
    then
  then
  
  \ Try to find a factor
  n b1 p-1-factor to d
  
  \ Print result
  d bn-len@ 0= if
    s" none" type cr
  else
    d bn.
    cr
  then
  
  d bn-free
  n bn-free ;

main
bye