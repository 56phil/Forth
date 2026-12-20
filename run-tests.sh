#!/bin/sh
# Golden-output and exit-status tests for the demo programs.
# Run from anywhere: cd "$(dirname "$0")".
set -u
cd "$(dirname "$0")" || exit 1

pass=0
fail=0

fail_case() {
  fail=$((fail + 1))
  printf 'FAIL: %s\n' "$1"
  shift
  while [ "$#" -gt 0 ]; do
    printf '  %s\n' "$1"
    shift
  done
}

# run NAME EXPECTED_STDOUT EXPECTED_STATUS COMMAND...
run() {
  name=$1 want_out=$2 want_status=$3
  shift 3
  got=$("$@" 2>/dev/null)
  status=$?
  if [ "$status" -ne "$want_status" ]; then
    fail_case "$name" "expected status $want_status, got $status"
    return
  fi
  if [ "$got" != "$want_out" ]; then
    fail_case "$name" "expected stdout [$want_out]" "got stdout [$got]"
    return
  fi
  pass=$((pass + 1))
}

# run_err NAME EXPECTED_STDERR_SUBSTRING EXPECTED_STATUS COMMAND...
run_err() {
  name=$1 want_err=$2 want_status=$3
  shift 3
  got_err=$("$@" 2>&1 >/dev/null)
  status=$?
  if [ "$status" -ne "$want_status" ]; then
    fail_case "$name" "expected status $want_status, got $status"
    return
  fi
  case "$got_err" in
    *"$want_err"*) pass=$((pass + 1)) ;;
    *) fail_case "$name" "expected stderr containing [$want_err]" "got [$got_err]" ;;
  esac
}

count_words() {
  name=$1 want=$2
  shift 2
  got=$("$@" | wc -w | tr -d ' ')
  if [ "$got" = "$want" ]; then
    pass=$((pass + 1))
  else
    fail_case "$name" "expected $want words, got $got"
  fi
}

count_bytes() {
  name=$1 want=$2
  shift 2
  got=$("$@" | wc -c | tr -d ' ')
  if [ "$got" = "$want" ]; then
    pass=$((pass + 1))
  else
    fail_case "$name" "expected $want bytes, got $got"
  fi
}

# run_match NAME EXPECTED_STDOUT_SUBSTRING EXPECTED_STATUS COMMAND...
run_match() {
  name=$1 want=$2 want_status=$3
  shift 3
  got=$("$@" 2>/dev/null)
  status=$?
  if [ "$status" -ne "$want_status" ]; then
    fail_case "$name" "expected status $want_status, got $status"
    return
  fi
  case "$got" in
    *"$want"*) pass=$((pass + 1)) ;;
    *) fail_case "$name" "expected stdout containing [$want]" "got [$got]" ;;
  esac
}

# fib.fs
run "fib.fs 0" "" 0 ./fib.fs 0
run "fib.fs 1" "0" 0 ./fib.fs 1
run "fib.fs 10" "0 1 1 2 3 5 8 13 21 34" 0 ./fib.fs 10
run_err "fib.fs usage" "usage: fib.fs N" 2 ./fib.fs
run_err "fib.fs negative" "fib.fs: N must be a non-negative integer" 2 ./fib.fs -3

# fastfib.fs
run "fastfib 0" "0" 0 ./fastfib.fs 0
run "fastfib 1" "1" 0 ./fastfib.fs 1
run "fastfib 10" "55" 0 ./fastfib.fs 10
run "fastfib 100" "354224848179261915075" 0 ./fastfib.fs 100
run_err "fastfib usage" "usage: fastfib N" 2 ./fastfib.fs
run_err "fastfib junk" "fastfib: N must be a non-negative integer" 2 ./fastfib.fs xyz

# factorial.fs
run "factorial 0" "1" 0 ./factorial.fs 0
run "factorial 1" "1" 0 ./factorial.fs 1
run "factorial 20" "2432902008176640000" 0 ./factorial.fs 20
run "factorial 100" "93326215443944152681699238856266700490715968264381621468592963895217599993229915608941463976156518286253697920827223758251185210916864000000000000000000000000" 0 ./factorial.fs 100
count_bytes "factorial 1000 length" 2569 ./factorial.fs 1000
run_err "factorial usage" "usage: factorial N" 2 ./factorial.fs
run_err "factorial negative" "factorial: N must be a non-negative integer" 2 ./factorial.fs -3

# primes.fs
run "primes 1" "" 0 ./primes.fs 1
run "primes 30" "2 3 5 7 11 13 17 19 23 29" 0 ./primes.fs 30
count_words "pi(10^6)" 78498 ./primes.fs 1000000
run_err "primes usage" "usage: primes N" 2 ./primes.fs
run_err "primes negative" "primes: N must be a non-negative integer" 2 ./primes.fs -3

# pi.fs
run "pi 0" "3" 0 ./pi.fs 0
run "pi 1" "3.1" 0 ./pi.fs 1
run "pi 10" "3.1415926535" 0 ./pi.fs 10
run "pi 50" "3.14159265358979323846264338327950288419716939937510" 0 ./pi.fs 50
run "pi 100" "3.1415926535897932384626433832795028841971693993751058209749445923078164062862089986280348253421170679" 0 ./pi.fs 100
count_bytes "pi 1000 length" 1003 ./pi.fs 1000
run_err "pi usage" "usage: pi N" 2 ./pi.fs
run_err "pi negative" "pi: N must be a non-negative integer" 2 ./pi.fs -3

# isprime.fs
run "isprime 2" "prime" 0 ./isprime.fs 2
run "isprime 97" "prime" 0 ./isprime.fs 97
run "isprime 91" "composite" 0 ./isprime.fs 91
run "isprime 561" "composite" 0 ./isprime.fs 561
run "isprime 2^67-1" "composite" 0 ./isprime.fs 147573952589676412927
run "isprime 2^127-1" "prime" 0 ./isprime.fs 170141183460469231731687303715884105727
run_err "isprime usage" "usage: isprime N" 2 ./isprime.fs
run_err "isprime junk" "isprime: N must be a non-negative integer" 2 ./isprime.fs xyz

# factor.fs
run "factor 2" "2 = 2" 0 ./factor.fs 2
run "factor 360" "360 = 2^3 * 3^2 * 5" 0 ./factor.fs 360
run "factor 97" "97 = 97" 0 ./factor.fs 97
run "factor 2^67-1" "147573952589676412927 = 193707721 * 761838257287" 0 ./factor.fs 147573952589676412927
run "factor close 40" "10000000000000000016800000000000000005031 = 100000000000000000039 * 100000000000000000129" 0 ./factor.fs 10000000000000000016800000000000000005031
run_err "factor 1" "factor: N must be an integer >= 2" 2 ./factor.fs 1
run_err "factor usage" "usage: factor N" 2 ./factor.fs
run_err "factor junk" "factor: N must be an integer >= 2" 2 ./factor.fs xyz

# shebang-free invocation of a program
run "gforth pi.fs 10" "3.1415926535" 0 gforth pi.fs 10

# rsa.fs (keys are random, so check the round trip only)
run_match "rsa 64 roundtrip" "decrypted = 424242" 0 ./rsa.fs 64 424242
run_match "rsa 64 ok" "ok" 0 ./rsa.fs 64 424242
run_match "rsa 128 roundtrip" "decrypted = 999999999999" 0 ./rsa.fs 128 999999999999
run_err "rsa usage" "usage: rsa BITS MESSAGE" 2 ./rsa.fs
run_err "rsa bits" "rsa: BITS must be an integer >= 32" 2 ./rsa.fs 16 5
run_err "rsa message" "rsa: MESSAGE must be a non-negative integer" 2 ./rsa.fs 64 xyz
run_err "rsa too big" "rsa: MESSAGE must be less than the modulus" 2 ./rsa.fs 32 10000000000

# ecm.fs (seed comes from N, so these cases are deterministic)
run "ecm stage1 only" "none" 0 ./ecm.fs 1000036000099 100 101 40
run "ecm stage2 factor" "1000033" 0 ./ecm.fs 1000036000099 100 5000 40
run_err "ecm usage" "usage: ecm N [B1 B2 CURVES]" 2 ./ecm.fs
run_err "ecm odd" "ecm: N must be an odd integer >= 15" 2 ./ecm.fs 10
run_err "ecm args" "ecm: B1, B2, CURVES must be positive and B2 > B1" 2 ./ecm.fs 15 1 1 1

# pollard-p-1.fs (finds factors when p-1 is smooth)
run "p-1 15" "3" 0 ./pollard-p-1.fs 15 5
run "p-1 21" "3" 0 ./pollard-p-1.fs 21 5
run "p-1 561" "3" 0 ./pollard-p-1.fs 561 10
run_err "p-1 usage" "usage: pollard-p-1 N [B1]" 2 ./pollard-p-1.fs
run_err "p-1 junk" "pollard-p-1: N must be an integer >= 2" 2 ./pollard-p-1.fs xyz
run_err "p-1 one" "pollard-p-1: N must be an integer >= 2" 2 ./pollard-p-1.fs 1

printf '%d tests passed\n' "$pass"
if [ "$fail" -ne 0 ]; then
  printf '%d failed\n' "$fail"
  exit 1
fi
