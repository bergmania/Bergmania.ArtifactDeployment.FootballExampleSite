#!/usr/bin/env bash
# Decides whether a pipeline run may go to live without an approval. Prints auto=true or auto=false for
# $GITHUB_OUTPUT. Auto only when all of this holds:
#   - the merge job started the run (github-actions[bot]) on main, for the merge commit it handed over ($MERGED_SHA);
#   - that commit, and every commit since the last one a person let onto live, came from a merged Dependabot pull
#     request, according to GitHub's API (git author names can be set to anything).
# Anything else falls back to the live-slot environment and its approval, so a waiting build of yours never rides
# along with a Dependabot update.
set -euo pipefail

auto() { echo "auto=$1" >> "$GITHUB_OUTPUT"; echo "$2" | tee -a "$GITHUB_STEP_SUMMARY"; exit 0; }

[ "${WANTS_AUTO:-}" = true ] || auto false "Live waits for an approval."
[ "$GITHUB_REF" = refs/heads/main ] || auto false "Not main ($GITHUB_REF): live waits for an approval."
[ "${ACTOR:-}" = "github-actions[bot]" ] || auto false "Started by $ACTOR, not the merge job: live waits for an approval."
[ "${MERGED_SHA:-}" = "$GITHUB_SHA" ] || auto false "The run is for $GITHUB_SHA, not the merged update ${MERGED_SHA:-}: live waits for an approval."

from_dependabot() {
  gh api "repos/$GITHUB_REPOSITORY/commits/$1/pulls" \
    -q '[.[] | select(.merged_at != null and .user.login == "dependabot[bot]")] | length' | grep -qv '^0$'
}

# The newest commit a person let onto live: the last successful deployment through live-slot (approved by a person)
# or live-slot-auto (checked by this script).
last_live=""
newest=""
for environment in live-slot live-slot-auto; do
  while read -r id sha created; do
    state=$(gh api "repos/$GITHUB_REPOSITORY/deployments/$id/statuses" -q '.[0].state // empty')
    if [ "$state" = success ] && [[ "$created" > "$newest" ]]; then
      newest=$created; last_live=$sha; break
    fi
  done < <(gh api "repos/$GITHUB_REPOSITORY/deployments?environment=$environment&per_page=30" -q '.[] | "\(.id) \(.sha) \(.created_at)"')
done
[ -n "$last_live" ] || auto false "No earlier live deployment found: live waits for an approval."
git merge-base --is-ancestor "$last_live" "$GITHUB_SHA" || auto false "Live's ${last_live::7} isn't behind this commit: live waits for an approval."

for commit in $(git rev-list --first-parent "$last_live..$GITHUB_SHA"); do
  from_dependabot "$commit" || auto false "${commit::7} since live's ${last_live::7} isn't a merged Dependabot update: live waits for an approval."
done

auto true "Automatic live deployment: every commit since live's ${last_live::7} is a merged Dependabot update."
