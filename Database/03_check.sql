BEGIN;
DO $$
DECLARE
    attempt uuid;
    player text := gen_random_uuid()::text;
BEGIN
    IF (SELECT count(*) FROM rivers) <> 8
       OR (SELECT count(*) FROM fish_species) <> 14
       OR (SELECT count(*) FROM items) <> 15
       OR (SELECT count(*) FROM river_fish) <> 52
       OR (SELECT count(*) FROM bait_preferences) <> 70
    THEN RAISE EXCEPTION 'Incorrect seed'; END IF;

    IF (SELECT count(*) FROM (
        SELECT r.river_id, b.bait_id
        FROM river_fish r JOIN bait_preferences b USING (fish_id)
        JOIN items i ON i.id = b.bait_id AND i.kind = 'Bait'
        GROUP BY r.river_id, b.bait_id
        HAVING sum(r.population * b.affinity) > 0
    ) AS pairs) <> 40 THEN RAISE EXCEPTION 'Missing candidates'; END IF;

    IF to_regclass('"AspNetUsers"') IS NOT NULL THEN
        INSERT INTO "AspNetUsers" ("Id","EmailConfirmed","PhoneNumberConfirmed",
            "TwoFactorEnabled","LockoutEnabled","AccessFailedCount")
        VALUES (player,false,false,false,false,0);
    END IF;
    INSERT INTO players(user_id) VALUES (player);
    INSERT INTO inventory SELECT player, id, initial_qty FROM items WHERE initial_qty > 0;
    IF (SELECT sum(quantity) FROM inventory WHERE player_id = player) <> 12
    THEN RAISE EXCEPTION 'Starter kit'; END IF;
    BEGIN
        UPDATE players SET balance = -1 WHERE user_id = player;
        RAISE EXCEPTION 'Negative balance accepted';
    EXCEPTION WHEN check_violation THEN NULL;
    END;
    BEGIN
        UPDATE fish_species SET trophy_g = max_g + 1 WHERE id = 1;
        RAISE EXCEPTION 'Invalid threshold accepted';
    EXCEPTION WHEN check_violation THEN NULL;
    END;
    BEGIN
        DELETE FROM rivers WHERE id = 1;
        RAISE EXCEPTION 'Referenced river deleted';
    EXCEPTION WHEN foreign_key_violation THEN NULL;
    END;
    INSERT INTO fishing_attempts(player_id,river_id,fish_id,rod_id,float_id,
        bait_id,weight_g,state,bite_at,hook_deadline)
    VALUES (player,1,10,6,11,1,40,'Waiting',now(),now()+interval '2 seconds')
    RETURNING id INTO attempt;
    BEGIN
        INSERT INTO fishing_attempts(player_id,river_id,fish_id,rod_id,float_id,
            bait_id,weight_g,state,bite_at,hook_deadline)
        VALUES (player,1,10,6,11,1,40,'Waiting',now(),now()+interval '2 seconds');
        RAISE EXCEPTION 'Two active attempts';
    EXCEPTION WHEN unique_violation THEN NULL;
    END;
    UPDATE fishing_attempts SET state = 'PendingChoice' WHERE id = attempt;
    INSERT INTO catches(attempt_id,base_xp,sale_value,is_trophy)
    VALUES (attempt,3.4,1.6,false);
    BEGIN
        INSERT INTO catches SELECT * FROM catches WHERE attempt_id = attempt;
        RAISE EXCEPTION 'Duplicate catch';
    EXCEPTION WHEN unique_violation THEN NULL;
    END;
END $$;
ROLLBACK;

