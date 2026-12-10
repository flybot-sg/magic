/**
 *   Copyright (c) Rich Hickey. All rights reserved.
 *   The use and distribution terms for this software are covered by the
 *   Eclipse Public License 1.0 (http://opensource.org/licenses/eclipse-1.0.php)
 *   which can be found in the file epl-v10.html at the root of this distribution.
 *   By using this software in any fashion, you are agreeing to be bound by
 * 	 the terms of this license.
 *   You must not remove this notice, or any other, from this software.
 **/


using System;

using NUnit.Framework;
using static NExpect.Expectations;
using clojure.lang;
using NExpect;

namespace Clojure.Tests.LibTests
{
    [TestFixture]
    public class NumbersTests
    {
        #region Helpers

        private void ExpectInt32(object x)
        {
            Expect(x).To.Be.An.Instance.Of<Int32>();
        }

        private void ExpectSameObject(object x, object y)
        {
            Expect(Object.ReferenceEquals(x, y));
        }

        private void ExpectEqualObject(object x, object y)
        {
            Expect(x).To.Equal(y);
        }

        #endregion

        // Upstream has a region of commented-out reduce tests here, not ported.

        #region divide tests

        [Test]
        public void DivideByZeroFails()
        {
           // Upstream uses its own NUnit 2 style [ExpectedException] attribute, not ported.
           Expect(() => Numbers.BIDivide(BigInteger.One, BigInteger.Zero)).To.Throw<ArithmeticException>();
        }

        [Test]
        public void DivideReducesToIntOnDenomOne()
        {
            object o = Numbers.BIDivide(BigInteger.Create(75), BigInteger.Create(25));
            Expect(o).To.Equal(BigInt.fromLong(3));
        }

        [Test]
        public void DivideReturnsReducedRatio()
        {
            object o = Numbers.BIDivide(BigInteger.Create(42), BigInteger.Create(30));
            
            Expect(o).To.Be.An.Instance.Of<Ratio>();

            Ratio r = o as Ratio;
            Expect(r.numerator==BigInteger.Create(7));
            Expect(r.denominator==BigInteger.Create(5));
        }

        #endregion

        #region rationalize tests

        [Test]
        public void RationalizeTakesIntegerToBigInteger()
        {
            BigDecimal bd = BigDecimal.Parse("12345");
            object r = Numbers.rationalize(bd);
            Expect(r).To.Be.An.Instance.Of<BigInt>();
            BigInt bi = (BigInt)r;
            Expect(bi).To.Equal(BigInt.fromBigInteger(BigInteger.Parse("12345")));
        }

        [Test]
        // Upstream names it RationalizeTakesFractionToBigInteger.
        public void RationalizeTakesFractionToRatio()
        {
            BigDecimal bd = BigDecimal.Parse("123.45");
            object r = Numbers.rationalize(bd);
            Expect(r).To.Be.An.Instance.Of<Ratio>();
            Ratio rr = (Ratio)r;
            Ratio ratio = new Ratio(BigInteger.Create(12345/5), BigInteger.Create(100/5));
            Expect(rr).To.Equal(ratio);
        }

        [Test]
        // Upstream names it RaionalizeWorksOnDoubles.
        public void RationalizeWorksOnDoubles()
        {
            object r = Numbers.rationalize(0.0625);
            Expect(r).To.Be.An.Instance.Of<Ratio>();
            Ratio rr = (Ratio)r;
            Ratio ratio = new Ratio(BigInteger.Create(1), BigInteger.Create(16));
            Expect(rr).To.Equal(ratio);

        }

        // Upstream lacks this test.
        [Test]
        public void RationalizeReturnsLongUnchanged()
        {
            object l = 5L;
            Expect(Numbers.rationalize(l)).To.Be(l);
        }

        #endregion

        // Upstream lacks the num and abs tests.

        #region num tests

        [Test]
        public void NumNullIsNull()
        {
            Expect(Numbers.num((object)null)).To.Be.Null();
        }

        [Test]
        public void NumBoxedLongIsItself()
        {
            object x = 5L;
            Expect(Numbers.num(x)).To.Be(x);
        }

        [Test]
        public void NumNonNumericThrows()
        {
            Expect(() => Numbers.num((object)"a")).To.Throw<InvalidCastException>();
        }

        #endregion

        #region abs tests

        [TestCase(long.MinValue, long.MinValue)]
        [TestCase(long.MinValue + 1, long.MaxValue)]
        [TestCase(0L, 0L)]
        public void AbsLong(long x, long expected)
        {
            Expect(Numbers.abs(x)).To.Equal(expected);
        }

        [Test]
        public void AbsBoxedLong()
        {
            Expect(Numbers.abs((object)long.MinValue)).To.Equal(long.MinValue);
        }

        [Test]
        public void AbsBoxedIntWidensToLong()
        {
            Expect(Numbers.abs((object)int.MinValue)).To.Equal(2147483648L);
        }

        #endregion
    }
}
