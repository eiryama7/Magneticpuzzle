-- Run this file once when leaderboard_setup.sql was already applied before the
-- multiple-score fix. New projects only need the latest leaderboard_setup.sql.

drop index if exists public.leaderboard_auth_user_stage_unique;

create table if not exists public.leaderboard_submission_limits (
    auth_user_id uuid not null,
    stage_id text not null,
    last_submitted_at timestamptz not null,
    primary key (auth_user_id, stage_id),
    constraint leaderboard_submission_limit_stage_check check (
        stage_id in ('1-1', '1-2', '1-3', '1-4', '1-5', '1-6', '1-7', '2-1')
    )
);

alter table public.leaderboard_submission_limits enable row level security;
revoke all on table public.leaderboard_submission_limits from anon, authenticated;

create or replace function public.submit_best_score(
    p_stage_id text,
    p_display_name text,
    p_score integer
)
returns integer
language plpgsql
security definer
set search_path = ''
as $$
declare
    v_user_id uuid := auth.uid();
    v_display_name text := btrim(p_display_name);
    v_now timestamptz := clock_timestamp();
    v_allowed_at timestamptz;
begin
    if v_user_id is null then
        raise exception using errcode = '42501', message = 'Authentication is required.';
    end if;

    if p_stage_id is null or p_stage_id not in ('1-1', '1-2', '1-3', '1-4', '1-5', '1-6', '1-7', '2-1') then
        raise exception using errcode = '22023', message = 'Invalid stage ID.';
    end if;

    if v_display_name is null
       or char_length(v_display_name) not between 1 and 16
       or v_display_name ~ '[<>[:cntrl:]]' then
        raise exception using errcode = '22023', message = 'Invalid display name.';
    end if;

    if p_score is null or p_score < 0 then
        raise exception using errcode = '22023', message = 'Invalid score.';
    end if;

    insert into public.leaderboard_submission_limits (
        auth_user_id,
        stage_id,
        last_submitted_at
    )
    values (
        v_user_id,
        p_stage_id,
        v_now
    )
    on conflict (auth_user_id, stage_id)
    do update set
        last_submitted_at = excluded.last_submitted_at
    where public.leaderboard_submission_limits.last_submitted_at <= v_now - interval '5 seconds'
    returning last_submitted_at into v_allowed_at;

    if v_allowed_at is null then
        raise exception using errcode = 'P0001', message = 'Please wait 5 seconds before submitting again.';
    end if;

    insert into public.leaderboard_scores (
        auth_user_id,
        legacy_player_key,
        stage_id,
        display_name,
        best_score,
        last_submitted_at,
        updated_at
    )
    values (
        v_user_id,
        null,
        p_stage_id,
        v_display_name,
        p_score,
        v_now,
        v_now
    );

    return p_score;
end;
$$;

revoke execute on function public.submit_best_score(text, text, integer) from public, anon;
grant execute on function public.submit_best_score(text, text, integer) to authenticated;

comment on table public.leaderboard_scores is
    'Append-only stage leaderboard entries. Legacy rows and authenticated submissions are never overwritten by the RPC.';

comment on function public.submit_best_score(text, text, integer) is
    'Appends each accepted score as an independent entry and enforces a five-second submission interval.';

-- Rows created before this fix contain only the old best score. If their name was
-- overwritten during testing, the original name cannot be reconstructed. Correct
-- or delete those test rows manually in Table Editor if necessary.
