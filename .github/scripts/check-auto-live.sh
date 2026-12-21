#!/usr/bin/env bash
# Decides whether a pipeline run may go to live without an approval. Writes auto=true or auto=false to
# $GITHUB_OUTPUT. Auto only when all of this holds:
#   - the merge job started the run (github-actions[bot]) on main, for the merge commit it handed over ($MERGED_SHA);
#   - every commit since the one live got from its last swap is a Dependabot pull request that the merge job itself
#     merged, according to GitHub's API (git author names can be set to anything).
# The baseline comes from pipeline.yml's own runs on main whose swap into live succeeded, not from deployment records,
# which anyone with write access can create. Anything that doesn't check out falls back to the live-slot environment
# and its approval, so a build of yours that waits for live never rides along with an update.
set -euo pipefail

auto() { echo "auto=$1" >> "$GITHUB_OUTPUT"; echo "$2" | tee -a "$GITHUB_STEP_SUMMARY"; exit 0; }
api() { gh api "repos/$GITHUB_REPOSITORY/$1" "${@:2}"; }

[ "${WANTS_AUTO:-}" = true ] || auto false "Live waits for an approval."
[ "$GITHUB_REF" = refs/heads/main ] || auto false "Not main ($GITHUB_REF): live waits for an approval."
[ "${ACTOR:-}" = "github-actions[bot]" ] || auto false "Started by ${ACTOR:-nobody}, not the merge job: live waits for an approval."
# A newer merge landed before this run started, so its own run takes both updates to live. Skip live here rather than
# wait for an approval nobody needs to give.
if [ "${MERGED_SHA:-}" != "$GITHUB_SHA" ]; then
  echo "skip=true" >> "$GITHUB_OUTPUT"
  auto false "The run is for $GITHUB_SHA, not the merged update ${MERGED_SHA:-}: a newer merge's run takes it to live."
fi

# A commit counts only if it's the merge of a Dependabot pull request that the merge job (github-actions[bot]) merged.
merged_by_the_job() {
  local number
  for number in $(api "commits/$1/pulls" -q '.[] | select(.merged_at != null and .user.login == "dependabot[bot]") | .number'); do
    [ "$(api "pulls/$number" -q '.merged_by.login')" = "github-actions[bot]" ] \
      && [ "$(api "pulls/$number" -q '.merge_commit_sha')" = "$1" ] && return 0
  done
  return 1
}

# Live's commit: the newest run of pipeline.yml on main whose swap into live succeeded and that wasn't rolled back.
last_live=""
while read -r run sha; do
  all_jobs=$(api "actions/runs/$run/jobs?per_page=100")
  jobs=$(jq '[.jobs[] | select(.conclusion == "success") | .name]' <<<"$all_jobs")
  if jq -e 'index("Swap slot into live") or index("Swap anyway (slot tests failed)")' <<<"$jobs" >/dev/null \
     && ! jq -e 'index("Roll back live (after swap)")' <<<"$jobs" >/dev/null; then
    last_live=$sha
    swapped_at=$(jq -r '[.jobs[] | select(.name == "Swap slot into live" or .name == "Swap anyway (slot tests failed)") | .started_at] | min' <<<"$all_jobs")
    break
  fi
done < <(api "actions/workflows/pipeline.yml/runs?branch=main&per_page=50" | jq -r --arg repo "$GITHUB_REPOSITORY" '.workflow_runs[]
    | select(.path == ".github/workflows/pipeline.yml" and .head_branch == "main" and .head_repository.full_name == $repo)
    | select(.event == "push" or (.event == "workflow_dispatch" and .triggering_actor.login == "github-actions[bot]"))
    | "\(.id) \(.head_sha)"')

[ -n "$last_live" ] || auto false "No earlier swap into live found: live waits for an approval."
git merge-base --is-ancestor "$last_live" origin/main 2>/dev/null || git merge-base --is-ancestor "$last_live" "$GITHUB_SHA" \
  || auto false "Live's ${last_live::7} isn't on main: live waits for an approval."

# Any manual promotion or rollback (promote-live.yml) started since that swap began, finished or not, may put something
# else on live: let a person look. Anything unclear counts as a promotion.
[[ "${swapped_at:-}" =~ ^20[0-9-]+T ]] || auto false "Couldn't tell when live's ${last_live::7} was swapped in: live waits for an approval."
promoted=$(api "actions/workflows/promote-live.yml/runs?created=>=$swapped_at&per_page=100" \
  | jq -r '[.workflow_runs[] | select(.conclusion != "cancelled" and .conclusion != "skipped")] | length') || promoted=unknown
[ "$promoted" = 0 ] || auto false "Live was promoted by hand since ${last_live::7}: live waits for an approval."
git merge-base --is-ancestor "$last_live" "$GITHUB_SHA" || auto false "Live's ${last_live::7} isn't behind this commit: live waits for an approval."

for commit in $(git rev-list --first-parent "$last_live..$GITHUB_SHA"); do
  merged_by_the_job "$commit" || auto false "${commit::7} since live's ${last_live::7} isn't a Dependabot update merged by the merge job: live waits for an approval."
done

auto true "Automatic live deployment: every commit since live's ${last_live::7} is a Dependabot update merged by the merge job."
