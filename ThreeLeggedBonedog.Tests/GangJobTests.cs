using ThreeLeggedBonedog.Bar;
using ThreeLeggedBonedog.Ledger;
using Xunit;

namespace LivingWasteland.MeitouMod
{
    /// <summary>Stands in for The Wasteland Remembers, which the bar finds by this name.</summary>
    public static class WastelandApi
    {
        public static readonly List<string[]> Calls = [];
        public static bool Ready;

        public static bool PostJob(string id, string title, string giver, string place, string objective, string reward, string source)
        {
            Calls.Add([id, title, giver, place, objective, reward, source]);
            return Ready;
        }

        public static bool CloseJob(string id, string source)
        {
            Calls.Add([id, source]);
            return false;
        }
    }
}

namespace ThreeLeggedBonedog.Tests
{
    public class GangJobTests
    {
        static readonly double Asked = 100;

        static FavourBook Parcel()
        {
            var book = new FavourBook();
            book.Begin(Errand.Parcel, Asked);
            Assert.Null(GangPages.Job(book));
            book.Answer(Reply.Third, Asked);
            return book;
        }

        [Fact]
        public void A_favour_is_a_job_once_it_is_agreed_to()
        {
            var book = Parcel();
            Assert.Equal(new("A parcel for the Grayflayers", "The Grayflayers", "It is by the door. Keep it there for two days. The Hounds may come asking.", "1,000 cats"), GangPages.Job(book));
            book.Begin(Errand.Seek, 130);
            book.Answer(Reply.HandOver, 130);
            Assert.Equal(("They will be back for it, and you haven't got it.", ""), (GangPages.Job(book)!.Objective, GangPages.Job(book)!.Reward));
            book.Begin(Errand.Empty, 160);
            book.Over(160);
            Assert.Null(GangPages.Job(book));

            // The list cuts longer ones short.
            foreach (var errand in Enum.GetValues<Errand>())
            {
                var any = new FavourBook();
                any.Begin(errand, 100);
                if (GangPages.Job(any) is not { } job) continue;
                Assert.InRange(job.Title.Length, 1, 80);
                Assert.InRange(job.Objective.Length, 1, 240);
                Assert.InRange(Math.Max(job.Giver.Length, job.Reward.Length), 1, 100);
            }
        }

        [Fact]
        public void The_other_mod_is_asked_until_it_takes_it()
        {
            var calls = LivingWasteland.MeitouMod.WastelandApi.Calls;
            calls.Clear();
            var job = GangPages.Job(Parcel());
            LivingWasteland.MeitouMod.WastelandApi.Ready = false;
            Assert.False(Guestbook.Job("rot.favour", "The Drowned Rat, outside Rot", job));
            LivingWasteland.MeitouMod.WastelandApi.Ready = true;
            Assert.True(Guestbook.Job("rot.favour", "The Drowned Rat, outside Rot", job));
            Assert.Equal(["rot.favour", job!.Title, "The Grayflayers", "The Drowned Rat, outside Rot", job.Objective, "1,000 cats", "The Three-Legged Bonedog"], calls[^1]);
            // Closing one it never had is nothing to ask again for.
            Assert.True(Guestbook.Job("rot.favour", "", null));
            Assert.Equal(["rot.favour", "The Three-Legged Bonedog"], calls[^1]);
        }
    }
}
