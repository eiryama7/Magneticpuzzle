-- Importing legacy scores
--
-- 1. Run leaderboard_setup.sql first.
-- 2. Run the CREATE TABLE statement below.
-- 3. In Supabase Table Editor, import the old CSV into leaderboard_legacy_import.
--    Expected CSV columns: player_id, name, score, game_id, created_at
--    player_id and created_at may be empty.
-- 4. Normalize game_id before continuing. Only 1-1 through 1-6 are accepted.
--    The old Unity prefab used "101" for multiple scenes, so a value of "101" cannot
--    be assigned to a stage automatically. Resolve such rows from the old DB context.
-- 5. Run the validation queries, then the INSERT transaction.

create table if not exists public.leaderboard_legacy_import (
    player_id text,
    name text,
    score integer,
    game_id text,
    created_at timestamptz
);

-- These queries must return no rows before import.
select *
from public.leaderboard_legacy_import
where game_id is null
   or game_id not in ('1-1', '1-2', '1-3', '1-4', '1-5', '1-6');

select *
from public.leaderboard_legacy_import
where name is null
   or char_length(btrim(name)) not between 1 and 16
   or btrim(name) ~ '[<>[:cntrl:]]'
   or score is null
   or score not between 0 and 1500;

begin;

with normalized as (
    select
        case
            when nullif(btrim(player_id), '') is not null
                then 'id:' || btrim(player_id)
            else 'name:' || lower(btrim(name))
        end as legacy_key,
        btrim(name) as normalized_name,
        score,
        game_id,
        coalesce(created_at, now()) as achieved_at
    from public.leaderboard_legacy_import
    where game_id in ('1-1', '1-2', '1-3', '1-4', '1-5', '1-6')
      and name is not null
      and char_length(btrim(name)) between 1 and 16
      and btrim(name) !~ '[<>[:cntrl:]]'
      and score between 0 and 1500
),
best_legacy_scores as (
    select distinct on (legacy_key, game_id)
        legacy_key,
        normalized_name,
        score,
        game_id,
        achieved_at
    from normalized
    order by legacy_key, game_id, score asc, achieved_at asc
)
insert into public.leaderboard_scores (
    auth_user_id,
    legacy_player_key,
    stage_id,
    display_name,
    best_score,
    last_submitted_at,
    updated_at
)
select
    null,
    legacy_key,
    game_id,
    normalized_name,
    score,
    achieved_at,
    achieved_at
from best_legacy_scores
on conflict (legacy_player_key, stage_id) where legacy_player_key is not null
do update set
    display_name = excluded.display_name,
    best_score = least(public.leaderboard_scores.best_score, excluded.best_score),
    updated_at = case
        when excluded.best_score < public.leaderboard_scores.best_score then excluded.updated_at
        else public.leaderboard_scores.updated_at
    end;

-- Review counts and top ten before COMMIT.
select stage_id, count(*) as score_count, min(best_score) as best_score
from public.leaderboard_scores
group by stage_id
order by stage_id;

select stage_id, display_name, best_score, updated_at
from (
    select
        stage_id,
        display_name,
        best_score,
        updated_at,
        row_number() over (
            partition by stage_id
            order by best_score asc, updated_at asc
        ) as rank_number
    from public.leaderboard_scores
) ranked
where rank_number <= 10
order by stage_id, rank_number;

commit;

-- Remove the staging table only after the migrated leaderboard is verified.
-- drop table public.leaderboard_legacy_import;
