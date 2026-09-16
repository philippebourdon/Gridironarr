interface EpisodeDate {
  airDate?: string;
  airDateUtc?: string;
  nflMetaGameKey?: string;
}

// NFLMeta currently supplies a calendar date, not a kickoff timestamp.
// Keep it timezone-free; native TV timestamps retain their existing behavior.
export default function getEpisodeDisplayDate(episode: EpisodeDate) {
  return episode.nflMetaGameKey && episode.airDate
    ? episode.airDate
    : episode.airDateUtc;
}
