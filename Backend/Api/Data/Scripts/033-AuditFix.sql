ALTER TABLE health.EventHistory RENAME COLUMN changed_at TO changedAt;
ALTER TABLE health.EventHistory RENAME COLUMN new_data TO newData;
ALTER TABLE health.MetricHistory RENAME COLUMN changed_at TO changedAt;
ALTER TABLE health.MetricHistory RENAME COLUMN new_data TO newData;

CREATE OR REPLACE FUNCTION health.capture_MetricHistory()
RETURNS TRIGGER AS $$
BEGIN
    IF TG_OP = 'UPDATE' THEN
        IF to_jsonb(OLD) IS NOT DISTINCT FROM to_jsonb(NEW) THEN
            RETURN NEW;
        END IF;
        IF NOT EXISTS (SELECT 1 FROM health.MetricHistory WHERE recordId = OLD.id) THEN
            INSERT INTO health.MetricHistory (recordId, personId, userId, operation, newData)
            VALUES (OLD.id, OLD.personid, OLD.userid, 'INSERT', to_jsonb(OLD));
        END IF;
        INSERT INTO health.MetricHistory (recordId, personId, userId, operation, newData)
        VALUES (NEW.id, NEW.personid, NEW.userid, 'UPDATE', to_jsonb(NEW));
        RETURN NEW;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM health.MetricHistory WHERE recordId = OLD.id) THEN
        INSERT INTO health.MetricHistory (recordId, personId, userId, operation, newData)
        VALUES (OLD.id, OLD.personid, OLD.userid, 'INSERT', to_jsonb(OLD));
    END IF;
    INSERT INTO health.MetricHistory (recordId, personId, userId, operation, newData)
    VALUES (OLD.id, OLD.personid, OLD.userid, 'DELETE', NULL);
    RETURN OLD;
END;
$$ LANGUAGE plpgsql;

CREATE OR REPLACE FUNCTION health.capture_EventHistory()
RETURNS TRIGGER AS $$
BEGIN
    IF TG_OP = 'UPDATE' THEN
        IF to_jsonb(OLD) IS NOT DISTINCT FROM to_jsonb(NEW) THEN
            RETURN NEW;
        END IF;
        IF NOT EXISTS (SELECT 1 FROM health.EventHistory WHERE recordId = OLD.id) THEN
            INSERT INTO health.EventHistory (recordId, personId, userId, operation, newData)
            VALUES (OLD.id, OLD.personid, OLD.userid, 'INSERT', to_jsonb(OLD));
        END IF;
        INSERT INTO health.EventHistory (recordId, personId, userId, operation, newData)
        VALUES (NEW.id, NEW.personid, NEW.userid, 'UPDATE', to_jsonb(NEW));
        RETURN NEW;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM health.EventHistory WHERE recordId = OLD.id) THEN
        INSERT INTO health.EventHistory (recordId, personId, userId, operation, newData)
        VALUES (OLD.id, OLD.personid, OLD.userid, 'INSERT', to_jsonb(OLD));
    END IF;
    INSERT INTO health.EventHistory (recordId, personId, userId, operation, newData)
    VALUES (OLD.id, OLD.personid, OLD.userid, 'DELETE', NULL);
    RETURN OLD;
END;
$$ LANGUAGE plpgsql;

