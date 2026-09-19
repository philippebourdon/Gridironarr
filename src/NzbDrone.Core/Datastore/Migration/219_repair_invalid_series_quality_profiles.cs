using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(219)]
    public class repair_invalid_series_quality_profiles : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Execute.Sql(@"
                UPDATE ""Series""
                SET ""QualityProfileId"" = (SELECT MIN(""Id"") FROM ""QualityProfiles"")
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM ""QualityProfiles""
                    WHERE ""QualityProfiles"".""Id"" = ""Series"".""QualityProfileId""
                )
                AND EXISTS (SELECT 1 FROM ""QualityProfiles"")");
        }
    }
}
