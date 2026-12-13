using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(220)]
    public class nfl_schedule : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("Episodes").AddColumn("NflKickoffUtc").AsDateTime().Nullable();
            Alter.Table("Episodes").AddColumn("NflGameStatus").AsString().Nullable();
            Alter.Table("Episodes").AddColumn("NflScheduleCheckedUtc").AsDateTime().Nullable();
        }
    }
}
