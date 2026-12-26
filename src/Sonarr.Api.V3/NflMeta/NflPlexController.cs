using System;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.Plex.Server;
using Sonarr.Http;

namespace Sonarr.Api.V3.NflMeta
{
    // Setup check: which Plex TV library holds the NFL library root, so the
    // refresh after each import reaches the right library.
    [V3ApiController("nflmeta")]
    public class NflPlexController : Controller
    {
        private readonly INotificationFactory _notificationFactory;
        private readonly IPlexServerService _plexServerService;

        public NflPlexController(INotificationFactory notificationFactory, IPlexServerService plexServerService)
        {
            _notificationFactory = notificationFactory;
            _plexServerService = plexServerService;
        }

        [HttpGet("plex/{id:int}/check")]
        public IActionResult Check(int id)
        {
            var definition = _notificationFactory.Find(id);
            if (definition?.Settings is not PlexServerSettings settings)
            {
                return NotFound(new { Message = "That Plex connection no longer exists." });
            }

            try
            {
                return Ok(new { Reachable = true, Result = _plexServerService.CheckNflLibrary(settings) });
            }
            catch (Exception ex)
            {
                return Ok(new { Reachable = false, ex.Message });
            }
        }
    }
}
