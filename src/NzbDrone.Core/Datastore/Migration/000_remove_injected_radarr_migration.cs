using FluentMigrator;

namespace NzbDrone.Core.Datastore.Migration
{
    [Maintenance(MigrationStage.BeforeAll, TransactionBehavior.None)]
    public class RemoveInjectedRadarrMigration : FluentMigrator.Migration
    {
        public override void Up()
        {
            if (Schema.Table("VersionInfo").Exists())
            {
                Delete.FromTable("VersionInfo")
                    .Row(new { Version = 111, Description = "remove_bitmetv" });
            }
        }

        public override void Down()
        {
            // No-op
        }
    }
}
