using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(218)]
    public class nflmeta_game_identity : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("Episodes").AddColumn("NflMetaGameKey").AsString().Nullable();
            Alter.Table("Episodes").AddColumn("NflMetaFilename").AsString().Nullable();
            Create.Index("IX_Episodes_NflMetaGameKey").OnTable("Episodes").OnColumn("NflMetaGameKey").Ascending().WithOptions().Unique();
        }
    }
}
