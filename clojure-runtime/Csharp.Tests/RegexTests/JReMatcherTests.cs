using System;
using System.Text.RegularExpressions;
using clojure.lang;
using NUnit.Framework;

namespace Csharp.Tests.RegexTests;

public class JReMatcherTests
{
    [TestCase("a", "a", "a")]
    [TestCase("a", "a\n", null)]
    [TestCase("^a$", "a\n", null)]
    [TestCase("x*$", "x\n", null)]
    [TestCase("a|b", "ab", null)]
    [TestCase("a|ab", "ab", "ab")]
    [TestCase(@"a\$", "a$x", null)]
    [TestCase(@"a\$", "a$", "a$")]
    [TestCase("", "", "")]
    [TestCase("", "x", null)]
    [TestCase("(?x)a # trailing comment", "a", "a")]
    [TestCase("(?x)a # trailing comment", "a\n", null)]
    [TestCase("(?x) a b", "ab", "ab")]
    [TestCase("a#b", "a#b", "a#b")]
    public void MatchesWholeString(string pattern, string s, string expected)
    {
        var m = new JReMatcher(new Regex(pattern), s);
        Assert.That(m.matches() ? m.group() : null, Is.EqualTo(expected));
    }

    [Test]
    public void MatchesKeepsOptions()
    {
        var m = new JReMatcher(new Regex("a", RegexOptions.IgnoreCase), "A");
        Assert.That(m.matches(), Is.True);
    }

    [Test]
    public void MatchesKeepsTimeout()
    {
        var timeout = TimeSpan.FromMilliseconds(10);
        var m = new JReMatcher(new Regex("(a+)+b", RegexOptions.None, timeout), new string('a', 5000) + "c");
        Assert.Throws<RegexMatchTimeoutException>(() => m.matches());
    }

    [Test]
    public void MatchesLeavesFindUnanchored()
    {
        var re = new Regex("a");
        Assert.That(new JReMatcher(re, "aa").matches(), Is.False);
        Assert.That(new JReMatcher(re, "ba").find(), Is.True);
    }

    [Test]
    public void GroupIsNullWhenItDidNotParticipate()
    {
        var m = new JReMatcher(new Regex("(a)|(b)"), "b");
        Assert.That(m.matches(), Is.True);
        Assert.That(m.group(1), Is.Null);
        Assert.That(m.group(2), Is.EqualTo("b"));
    }

    [Test]
    public void GroupIsEmptyWhenItMatchedEmpty()
    {
        var m = new JReMatcher(new Regex("(a*)b"), "b");
        Assert.That(m.matches(), Is.True);
        Assert.That(m.group(1), Is.EqualTo(""));
    }
}
