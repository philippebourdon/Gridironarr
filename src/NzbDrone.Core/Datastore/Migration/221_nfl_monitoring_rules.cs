using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    // Saved NFL selection rules. Existing monitored games become single-game
    // rules so an upgrade keeps exactly what the owner had selected.
    [Migration(221)]
    public class nfl_monitoring_rules : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Create.TableForModel("NflMonitoringRules")
                  .WithColumn("Kind").AsInt32().NotNullable()
                  .WithColumn("FromYear").AsInt32().Nullable()
                  .WithColumn("ToYear").AsInt32().Nullable()
                  .WithColumn("Week").AsInt32().Nullable()
                  .WithColumn("Team").AsString().Nullable()
                  .WithColumn("GameKey").AsString().Nullable()
                  .WithColumn("Added").AsDateTime().NotNullable();

            Execute.Sql(@"INSERT INTO ""NflMonitoringRules"" (""Kind"", ""GameKey"", ""Added"")
                          SELECT 1, ""NflMetaGameKey"", CURRENT_TIMESTAMP FROM ""Episodes""
                          WHERE ""Monitored"" = true AND ""NflMetaGameKey"" IS NOT NULL");
        }
    }
}
