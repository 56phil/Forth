#! /opt/homebrew/bin/gforth
require ./bignum.fs

\ factorial — print N! for a non-negative integer N.
\ Usage: factorial N
\
\ Multiply 1*2*...*N with the bignum core.  While a factor fits one limb
\ the product uses bn-mul-cell; the general bn-mul takes over at 10^9, so
\ the count is not limited by limb size.

\ digits of a cell value; 0 counts as one digit
: cell-digits ( u -- u )
  { u } 1 { k }
  begin u 10 >= while
    u 10 / to u
    k 1+ to k
  repeat
  k ;

\ digits of N! are at most N * digits(N); a factor adds at most digits(N)
\ limbs, hence the extra term
: fact-limbs ( n -- u )
  { n } n cell-digits { d }
  n d * d + 9 / 3 + ;

: factorial ( n -- )
  { n } 0 0 0 0 { cap a b r }
  n 0 max to n
  n fact-limbs to cap
  cap bn-alloc to a
  cap bn-alloc to b
  cap bn-alloc to r
  1 a bn-set-u
  n 1 max 1+ 2 ?do
    i bn-radix < if
      i a r bn-mul-cell
    else
      i b bn-set-u
      a b r bn-mul
    then
    r a bn-copy
  loop
  a bn.
  cr
  a bn-free  b bn-free  r bn-free ;

: usage ( -- )
  s" usage: factorial N" stderr write-line drop
  2 (bye) ;

: main ( -- )
  next-arg
  dup 0= if 2drop usage then
  s>number? 0= if
    s" factorial: N must be a non-negative integer" stderr write-line drop
    2 (bye)
  then
  drop
  dup 0< if
    s" factorial: N must be a non-negative integer" stderr write-line drop
    2 (bye)
  then
  factorial ;

main
bye
