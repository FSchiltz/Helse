DO $$
BEGIN
  IF EXISTS(SELECT *
    FROM information_schema.columns
    WHERE table_name='EventHistory' and column_name='changed_at')
  THEN
      ALTER TABLE "health"."EventHistory" RENAME COLUMN "changed_at" TO "changedAt";
      ALTER TABLE "health"."EventHistory" RENAME COLUMN "new_data" TO "newData";
  END IF;
END $$;

DO $$
BEGIN
  IF EXISTS(SELECT *
    FROM information_schema.columns
    WHERE table_name='MetricHistory' and column_name='changed_at')
  THEN
      ALTER TABLE "health"."MetricHistory" RENAME COLUMN "changed_at" TO "changedAt";
      ALTER TABLE "health"."MetricHistory" RENAME COLUMN "new_data" TO "newData";
  END IF;
END $$;