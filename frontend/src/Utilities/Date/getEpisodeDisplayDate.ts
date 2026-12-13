interface EpisodeDate {
  airDate?: string;
  airDateUtc?: string;
  nflMetaGameKey?: string;
  nflKickoffUtc?: string;
  nflGameStatus?: string;
}

// Calendar-only entries keep the published day in every timezone.
export default function getEpisodeDisplayDate(episode: EpisodeDate) {
  return episode.nflMetaGameKey && !episode.nflKickoffUtc && episode.airDate
    ? episode.airDate
    : episode.airDateUtc;
}
