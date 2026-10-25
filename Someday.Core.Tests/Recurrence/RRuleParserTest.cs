using System;
using NodaTime;
using Someday.Core.Recurrence;

namespace Someday.Core.Tests.Recurrence;

public class RRuleParserTest
{
    [Theory]
    [InlineData("RRULE:FREQ=DAILY")]
    [InlineData("RRULE:FREQ=WEEKLY;INTERVAL=2;BYDAY=TU,TH;WKST=SU")]
    [InlineData("RRULE:FREQ=MONTHLY;COUNT=8;BYDAY=-1FR")]
    [InlineData("RRULE:FREQ=MONTHLY;BYDAY=MO,TU,WE,TH,FR;BYSETPOS=-1")]
    [InlineData("RRULE:FREQ=YEARLY;UNTIL=20301231;BYMONTH=11;BYDAY=4TH")]
    [InlineData("RRULE:FREQ=DAILY;UNTIL=20261102T140000Z")]
    [InlineData("RRULE:RSCALE=HEBREW;FREQ=YEARLY;BYMONTH=5L;BYMONTHDAY=8;SKIP=FORWARD")]
    [InlineData("RRULE:RSCALE=ISLAMIC-TBLA;FREQ=MONTHLY;BYMONTHDAY=30;SKIP=BACKWARD")]
    [InlineData("RRULE:RSCALE=GREGORIAN;FREQ=YEARLY;SKIP=FORWARD")]
    [InlineData("RRULE:RSCALE=ISLAMIC-UMALQURA;FREQ=YEARLY;X-SOMEDAY-DAYOFFSET=-1")]
    public void Parse_ThenWrite_RoundTrips(string text)
    {
        Assert.Equal(text, RRuleWriter.Write(RRuleParser.Parse(text)));
    }

    [Fact]
    public void Parse_AcceptsMissingPrefixAnyOrderAndAnyCase()
    {
        var rule = RRuleParser.Parse("skip=forward;bymonthday=8;bymonth=5l;freq=yearly;rscale=hebrew");
        Assert.Equal("RRULE:RSCALE=HEBREW;FREQ=YEARLY;BYMONTH=5L;BYMONTHDAY=8;SKIP=FORWARD", RRuleWriter.Write(rule));
    }

    [Fact]
    public void Parse_ProducesEquivalentRule()
    {
        var expected = new RecurrenceRule
        {
            Frequency = Frequency.Yearly,
            Scale = CalendarSystem.HebrewCivil,
            ByMonth = [new RScaleMonth(5, IsLeap: true)],
            ByMonthDay = [8],
            Skip = SkipMode.Forward
        };
        Assert.Equal(expected, RRuleParser.Parse("RRULE:RSCALE=HEBREW;FREQ=YEARLY;BYMONTH=5L;BYMONTHDAY=8;SKIP=FORWARD"));
    }

    [Fact]
    public void Parse_Until()
    {
        Assert.Equal(new RecurrenceUntil.Date(new LocalDate(2030, 12, 31)),
            RRuleParser.Parse("FREQ=DAILY;UNTIL=20301231").Until);
        Assert.Equal(new RecurrenceUntil.Moment(Instant.FromUtc(2026, 11, 2, 14, 0)),
            RRuleParser.Parse("FREQ=DAILY;UNTIL=20261102T140000Z").Until);
    }

    [Theory]
    [InlineData("COUNT=3")]
    [InlineData("FREQ=FORTNIGHTLY")]
    [InlineData("FREQ=YEARLY;FREQ=DAILY")]
    [InlineData("FREQ=DAILY;INTERVAL=0")]
    [InlineData("FREQ=DAILY;COUNT=3;UNTIL=20260101")]
    [InlineData("FREQ=WEEKLY;BYMONTHDAY=1")]
    [InlineData("FREQ=WEEKLY;BYDAY=1MO")]
    [InlineData("FREQ=MONTHLY;BYDAY=0MO")]
    [InlineData("FREQ=MONTHLY;BYMONTHDAY=32")]
    [InlineData("FREQ=YEARLY;SKIP=FORWARD")]
    [InlineData("FREQ=YEARLY;BYMONTH=5L")]
    [InlineData("FREQ=YEARLY;X-SOMEDAY-DAYOFFSET=1")]
    [InlineData("RSCALE=HEBREW;FREQ=YEARLY;X-SOMEDAY-DAYOFFSET=1")]
    [InlineData("RSCALE=ISLAMIC-UMALQURA;FREQ=YEARLY;X-SOMEDAY-DAYOFFSET=3")]
    [InlineData("RSCALE=GREGORIAN;FREQ=YEARLY;BYMONTH=13")]
    [InlineData("RSCALE=HEBREW;FREQ=YEARLY;BYMONTH=6L")]
    [InlineData("FREQ=DAILY;BYDAY=XX")]
    [InlineData("FREQ")]
    public void Parse_Malformed_ThrowsFormatException(string text)
    {
        Assert.Throws<FormatException>(() => RRuleParser.Parse(text));
    }

    [Theory]
    [InlineData("FREQ=HOURLY")]
    [InlineData("FREQ=YEARLY;BYWEEKNO=20")]
    [InlineData("FREQ=YEARLY;BYYEARDAY=100")]
    [InlineData("RSCALE=CHINESE;FREQ=YEARLY")]
    [InlineData("FREQ=DAILY;UNTIL=20260101T000000")]
    [InlineData("FREQ=DAILY;X-NAME=1")]
    public void Parse_Unsupported_ThrowsNotSupportedException(string text)
    {
        Assert.Throws<NotSupportedException>(() => RRuleParser.Parse(text));
    }
}
