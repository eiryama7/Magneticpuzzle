-- Run this file once in Supabase SQL Editor when the leaderboard database is
-- already installed. It removes the gameplay weight limit from score storage.
-- Unity still requires the current stage to be cleared before it calls this RPC.

begin;

alter table public.leaderboard_scores
    drop constraint if exists leaderboard_score_check;

alter table public.leaderboard_scores
    add constraint leaderboard_score_check check (best_score >= 0);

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

    if p_stage_id is null
       or p_stage_id not in ('1-1', '1-2', '1-3', '1-4', '1-5', '1-6', '1-7', '2-1') then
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

comment on function public.submit_best_score(text, text, integer) is
    'Appends each non-negative cleared-stage score and enforces a five-second submission interval.';

commit;

-- Both results must be true. If either is false, the old 15.00kg limit is still active.
select
    pg_get_functiondef(
        'public.submit_best_score(text,text,integer)'::regprocedure
    ) not like '%between 0 and 1500%' as function_updated,
    exists (
        select 1
        from pg_constraint
        where conrelid = 'public.leaderboard_scores'::regclass
          and conname = 'leaderboard_score_check'
          and pg_get_constraintdef(oid) like '%best_score%'
          and pg_get_constraintdef(oid) not like '%1500%'
    ) as score_constraint_updated;
