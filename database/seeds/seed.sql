-- =====================================================
-- MEDICINE FINDER - DEVELOPMENT SEED DATA
-- SQL Server / SSMS
--
-- Prerequisite: run this against a database that already
-- contains the 14 tables in ../schema.sql.
--
-- This script is idempotent: it can be run more than once
-- without duplicating the records it inserts.
-- =====================================================

SET XACT_ABORT ON;
BEGIN TRANSACTION;

-- The BCrypt hash below is for the test password: Password123!
-- Use the API registration endpoint for any real user account.
DECLARE @TestPasswordHash NVARCHAR(255) =
    N'$2a$11$W2JpIyY54bZh37uYXRJC4uK2Y4cMAnRDuYLAFwMdBSvnvxvXYueLq';

-- =====================================================
-- INGREDIENTS
-- =====================================================
IF NOT EXISTS (SELECT 1 FROM INGREDIENT WHERE ingredient_name = N'Paracetamol')
    INSERT INTO INGREDIENT (ingredient_name) VALUES (N'Paracetamol');

IF NOT EXISTS (SELECT 1 FROM INGREDIENT WHERE ingredient_name = N'Ibuprofen')
    INSERT INTO INGREDIENT (ingredient_name) VALUES (N'Ibuprofen');

IF NOT EXISTS (SELECT 1 FROM INGREDIENT WHERE ingredient_name = N'Amoxicillin / Clavulanic acid')
    INSERT INTO INGREDIENT (ingredient_name) VALUES (N'Amoxicillin / Clavulanic acid');

IF NOT EXISTS (SELECT 1 FROM INGREDIENT WHERE ingredient_name = N'Metformin')
    INSERT INTO INGREDIENT (ingredient_name) VALUES (N'Metformin');

IF NOT EXISTS (SELECT 1 FROM INGREDIENT WHERE ingredient_name = N'Omeprazole')
    INSERT INTO INGREDIENT (ingredient_name) VALUES (N'Omeprazole');

DECLARE @ParacetamolId INT = (
    SELECT ingredient_id FROM INGREDIENT WHERE ingredient_name = N'Paracetamol'
);
DECLARE @IbuprofenId INT = (
    SELECT ingredient_id FROM INGREDIENT WHERE ingredient_name = N'Ibuprofen'
);
DECLARE @AmoxicillinId INT = (
    SELECT ingredient_id FROM INGREDIENT
    WHERE ingredient_name = N'Amoxicillin / Clavulanic acid'
);
DECLARE @MetforminId INT = (
    SELECT ingredient_id FROM INGREDIENT WHERE ingredient_name = N'Metformin'
);
DECLARE @OmeprazoleId INT = (
    SELECT ingredient_id FROM INGREDIENT WHERE ingredient_name = N'Omeprazole'
);

-- =====================================================
-- MEDICINES
-- =====================================================
IF NOT EXISTS (
    SELECT 1 FROM MEDICINE
    WHERE name = N'Panadol' AND brand_name = N'GSK' AND dosage_strength = N'500 mg'
)
    INSERT INTO MEDICINE (name, brand_name, ingredient_id, dosage_strength, route, dosage_form)
    VALUES (N'Panadol', N'GSK', @ParacetamolId, N'500 mg', N'Oral', N'Tablet');

IF NOT EXISTS (
    SELECT 1 FROM MEDICINE
    WHERE name = N'Adol' AND brand_name = N'Hikma' AND dosage_strength = N'500 mg'
)
    INSERT INTO MEDICINE (name, brand_name, ingredient_id, dosage_strength, route, dosage_form)
    VALUES (N'Adol', N'Hikma', @ParacetamolId, N'500 mg', N'Oral', N'Tablet');

IF NOT EXISTS (
    SELECT 1 FROM MEDICINE
    WHERE name = N'Brufen' AND brand_name = N'Abbott' AND dosage_strength = N'400 mg'
)
    INSERT INTO MEDICINE (name, brand_name, ingredient_id, dosage_strength, route, dosage_form)
    VALUES (N'Brufen', N'Abbott', @IbuprofenId, N'400 mg', N'Oral', N'Tablet');

IF NOT EXISTS (
    SELECT 1 FROM MEDICINE
    WHERE name = N'Amoclan' AND brand_name = N'Hikma' AND dosage_strength = N'1 g'
)
    INSERT INTO MEDICINE (name, brand_name, ingredient_id, dosage_strength, route, dosage_form)
    VALUES (N'Amoclan', N'Hikma', @AmoxicillinId, N'1 g', N'Oral', N'Tablet');

IF NOT EXISTS (
    SELECT 1 FROM MEDICINE
    WHERE name = N'Glucophage' AND brand_name = N'Merck' AND dosage_strength = N'500 mg'
)
    INSERT INTO MEDICINE (name, brand_name, ingredient_id, dosage_strength, route, dosage_form)
    VALUES (N'Glucophage', N'Merck', @MetforminId, N'500 mg', N'Oral', N'Tablet');

IF NOT EXISTS (
    SELECT 1 FROM MEDICINE
    WHERE name = N'Losec' AND brand_name = N'AstraZeneca' AND dosage_strength = N'20 mg'
)
    INSERT INTO MEDICINE (name, brand_name, ingredient_id, dosage_strength, route, dosage_form)
    VALUES (N'Losec', N'AstraZeneca', @OmeprazoleId, N'20 mg', N'Oral', N'Capsule');

DECLARE @PanadolId INT = (
    SELECT TOP (1) medicine_id FROM MEDICINE
    WHERE name = N'Panadol' AND brand_name = N'GSK' AND dosage_strength = N'500 mg'
    ORDER BY medicine_id
);
DECLARE @AdolId INT = (
    SELECT TOP (1) medicine_id FROM MEDICINE
    WHERE name = N'Adol' AND brand_name = N'Hikma' AND dosage_strength = N'500 mg'
    ORDER BY medicine_id
);
DECLARE @BrufenId INT = (
    SELECT TOP (1) medicine_id FROM MEDICINE
    WHERE name = N'Brufen' AND brand_name = N'Abbott' AND dosage_strength = N'400 mg'
    ORDER BY medicine_id
);
DECLARE @AmoclanId INT = (
    SELECT TOP (1) medicine_id FROM MEDICINE
    WHERE name = N'Amoclan' AND brand_name = N'Hikma' AND dosage_strength = N'1 g'
    ORDER BY medicine_id
);
DECLARE @GlucophageId INT = (
    SELECT TOP (1) medicine_id FROM MEDICINE
    WHERE name = N'Glucophage' AND brand_name = N'Merck' AND dosage_strength = N'500 mg'
    ORDER BY medicine_id
);
DECLARE @LosecId INT = (
    SELECT TOP (1) medicine_id FROM MEDICINE
    WHERE name = N'Losec' AND brand_name = N'AstraZeneca' AND dosage_strength = N'20 mg'
    ORDER BY medicine_id
);

-- =====================================================
-- ALTERNATIVES
-- =====================================================
IF NOT EXISTS (
    SELECT 1 FROM ALTERNATIVE
    WHERE medicine_id = @PanadolId AND alt_medicine_id = @AdolId
)
    INSERT INTO ALTERNATIVE (medicine_id, alt_medicine_id)
    VALUES (@PanadolId, @AdolId);

IF NOT EXISTS (
    SELECT 1 FROM ALTERNATIVE
    WHERE medicine_id = @AdolId AND alt_medicine_id = @PanadolId
)
    INSERT INTO ALTERNATIVE (medicine_id, alt_medicine_id)
    VALUES (@AdolId, @PanadolId);

-- =====================================================
-- PROVIDERS AND WORKING HOURS
-- =====================================================
IF NOT EXISTS (SELECT 1 FROM PROVIDER WHERE name = N'Nile Pharmacy' AND city = N'Cairo')
    INSERT INTO PROVIDER (name, city, address, latitude, longitude, is_closed)
    VALUES (N'Nile Pharmacy', N'Cairo', N'15 Tahrir Square, Downtown', 30.044400, 31.235700, 0);

IF NOT EXISTS (SELECT 1 FROM PROVIDER WHERE name = N'Garden City Pharmacy' AND city = N'Cairo')
    INSERT INTO PROVIDER (name, city, address, latitude, longitude, is_closed)
    VALUES (N'Garden City Pharmacy', N'Cairo', N'7 Corniche El Nil, Garden City', 30.037800, 31.229400, 0);

IF NOT EXISTS (SELECT 1 FROM PROVIDER WHERE name = N'Heliopolis Care Pharmacy' AND city = N'Cairo')
    INSERT INTO PROVIDER (name, city, address, latitude, longitude, is_closed)
    VALUES (N'Heliopolis Care Pharmacy', N'Cairo', N'25 Baghdad Street, Heliopolis', 30.087800, 31.326200, 0);

DECLARE @NilePharmacyId INT = (
    SELECT TOP (1) provider_id FROM PROVIDER
    WHERE name = N'Nile Pharmacy' AND city = N'Cairo' ORDER BY provider_id
);
DECLARE @GardenCityPharmacyId INT = (
    SELECT TOP (1) provider_id FROM PROVIDER
    WHERE name = N'Garden City Pharmacy' AND city = N'Cairo' ORDER BY provider_id
);
DECLARE @HeliopolisPharmacyId INT = (
    SELECT TOP (1) provider_id FROM PROVIDER
    WHERE name = N'Heliopolis Care Pharmacy' AND city = N'Cairo' ORDER BY provider_id
);

;WITH Days AS (
    SELECT CAST(1 AS TINYINT) AS day_of_week UNION ALL
    SELECT 2 UNION ALL SELECT 3 UNION ALL SELECT 4 UNION ALL
    SELECT 5 UNION ALL SELECT 6 UNION ALL SELECT 7
)
INSERT INTO PROVIDER_WORKING_HOURS
    (provider_id, day_of_week, open_time, close_time, is_closed)
SELECT p.provider_id,
       d.day_of_week,
       CASE WHEN p.provider_id = @GardenCityPharmacyId AND d.day_of_week = 5
            THEN NULL ELSE CAST('09:00' AS TIME) END,
       CASE WHEN p.provider_id = @GardenCityPharmacyId AND d.day_of_week = 5
            THEN NULL ELSE CAST('23:00' AS TIME) END,
       CASE WHEN p.provider_id = @GardenCityPharmacyId AND d.day_of_week = 5
            THEN 1 ELSE 0 END
FROM (VALUES (@NilePharmacyId), (@GardenCityPharmacyId), (@HeliopolisPharmacyId)) AS p(provider_id)
CROSS JOIN Days AS d
WHERE NOT EXISTS (
    SELECT 1
    FROM PROVIDER_WORKING_HOURS h
    WHERE h.provider_id = p.provider_id AND h.day_of_week = d.day_of_week
);

-- =====================================================
-- LISTINGS
-- =====================================================
IF NOT EXISTS (
    SELECT 1 FROM LISTING WHERE medicine_id = @PanadolId AND provider_id = @NilePharmacyId
)
    INSERT INTO LISTING (medicine_id, provider_id, Price, stock_quantity, is_available)
    VALUES (@PanadolId, @NilePharmacyId, 55.00, 40, 1);

IF NOT EXISTS (
    SELECT 1 FROM LISTING WHERE medicine_id = @PanadolId AND provider_id = @GardenCityPharmacyId
)
    INSERT INTO LISTING (medicine_id, provider_id, Price, stock_quantity, is_available)
    VALUES (@PanadolId, @GardenCityPharmacyId, 58.00, 12, 1);

IF NOT EXISTS (
    SELECT 1 FROM LISTING WHERE medicine_id = @AdolId AND provider_id = @HeliopolisPharmacyId
)
    INSERT INTO LISTING (medicine_id, provider_id, Price, stock_quantity, is_available)
    VALUES (@AdolId, @HeliopolisPharmacyId, 48.00, 30, 1);

IF NOT EXISTS (
    SELECT 1 FROM LISTING WHERE medicine_id = @BrufenId AND provider_id = @NilePharmacyId
)
    INSERT INTO LISTING (medicine_id, provider_id, Price, stock_quantity, is_available)
    VALUES (@BrufenId, @NilePharmacyId, 75.00, 18, 1);

IF NOT EXISTS (
    SELECT 1 FROM LISTING WHERE medicine_id = @AmoclanId AND provider_id = @GardenCityPharmacyId
)
    INSERT INTO LISTING (medicine_id, provider_id, Price, stock_quantity, is_available)
    VALUES (@AmoclanId, @GardenCityPharmacyId, 190.00, 0, 0);

IF NOT EXISTS (
    SELECT 1 FROM LISTING WHERE medicine_id = @GlucophageId AND provider_id = @HeliopolisPharmacyId
)
    INSERT INTO LISTING (medicine_id, provider_id, Price, stock_quantity, is_available)
    VALUES (@GlucophageId, @HeliopolisPharmacyId, 62.50, 25, 1);

IF NOT EXISTS (
    SELECT 1 FROM LISTING WHERE medicine_id = @LosecId AND provider_id = @NilePharmacyId
)
    INSERT INTO LISTING (medicine_id, provider_id, Price, stock_quantity, is_available)
    VALUES (@LosecId, @NilePharmacyId, 120.00, 8, 1);

DECLARE @PanadolNileListingId INT = (
    SELECT TOP (1) listing_id FROM LISTING
    WHERE medicine_id = @PanadolId AND provider_id = @NilePharmacyId ORDER BY listing_id
);
DECLARE @PanadolGardenListingId INT = (
    SELECT TOP (1) listing_id FROM LISTING
    WHERE medicine_id = @PanadolId AND provider_id = @GardenCityPharmacyId ORDER BY listing_id
);
DECLARE @AmoclanGardenListingId INT = (
    SELECT TOP (1) listing_id FROM LISTING
    WHERE medicine_id = @AmoclanId AND provider_id = @GardenCityPharmacyId ORDER BY listing_id
);
DECLARE @GlucophageHeliopolisListingId INT = (
    SELECT TOP (1) listing_id FROM LISTING
    WHERE medicine_id = @GlucophageId AND provider_id = @HeliopolisPharmacyId ORDER BY listing_id
);

-- =====================================================
-- STOCK HISTORY
-- =====================================================
IF NOT EXISTS (
    SELECT 1 FROM STOCK_HISTORY
    WHERE listing_id = @PanadolNileListingId AND change_type = N'Initial seed'
)
    INSERT INTO STOCK_HISTORY (listing_id, quantity, change_type)
    VALUES (@PanadolNileListingId, 40, N'Initial seed');

IF NOT EXISTS (
    SELECT 1 FROM STOCK_HISTORY
    WHERE listing_id = @PanadolGardenListingId AND change_type = N'Initial seed'
)
    INSERT INTO STOCK_HISTORY (listing_id, quantity, change_type)
    VALUES (@PanadolGardenListingId, 12, N'Initial seed');

IF NOT EXISTS (
    SELECT 1 FROM STOCK_HISTORY
    WHERE listing_id = @AmoclanGardenListingId AND change_type = N'Initial seed'
)
    INSERT INTO STOCK_HISTORY (listing_id, quantity, change_type)
    VALUES (@AmoclanGardenListingId, 0, N'Initial seed');

IF NOT EXISTS (
    SELECT 1 FROM STOCK_HISTORY
    WHERE listing_id = @GlucophageHeliopolisListingId AND change_type = N'Initial seed'
)
    INSERT INTO STOCK_HISTORY (listing_id, quantity, change_type)
    VALUES (@GlucophageHeliopolisListingId, 25, N'Initial seed');

-- =====================================================
-- PATIENTS AND LOCATIONS
-- =====================================================
IF NOT EXISTS (
    SELECT 1 FROM PATIENT WHERE username_email = N'ahmed.test@medicinefinder.local'
)
    INSERT INTO PATIENT (name, username_email, password_hash, age, chronic_diseases)
    VALUES (N'Ahmed Test', N'ahmed.test@medicinefinder.local', @TestPasswordHash, 31, N'None');

IF NOT EXISTS (
    SELECT 1 FROM PATIENT WHERE username_email = N'sara.test@medicinefinder.local'
)
    INSERT INTO PATIENT (name, username_email, password_hash, age, chronic_diseases)
    VALUES (N'Sara Test', N'sara.test@medicinefinder.local', @TestPasswordHash, 46, N'Type 2 diabetes');

DECLARE @AhmedPatientId INT = (
    SELECT patient_id FROM PATIENT WHERE username_email = N'ahmed.test@medicinefinder.local'
);
DECLARE @SaraPatientId INT = (
    SELECT patient_id FROM PATIENT WHERE username_email = N'sara.test@medicinefinder.local'
);

IF NOT EXISTS (
    SELECT 1 FROM USER_LOCATION
    WHERE patient_id = @AhmedPatientId AND latitude = 30.044400 AND longitude = 31.235700
)
    INSERT INTO USER_LOCATION (patient_id, latitude, longitude)
    VALUES (@AhmedPatientId, 30.044400, 31.235700);

IF NOT EXISTS (
    SELECT 1 FROM USER_LOCATION
    WHERE patient_id = @SaraPatientId AND latitude = 30.037800 AND longitude = 31.229400
)
    INSERT INTO USER_LOCATION (patient_id, latitude, longitude)
    VALUES (@SaraPatientId, 30.037800, 31.229400);

DECLARE @AhmedLocationId INT = (
    SELECT TOP (1) location_id FROM USER_LOCATION
    WHERE patient_id = @AhmedPatientId AND latitude = 30.044400 AND longitude = 31.235700
    ORDER BY location_id
);
DECLARE @SaraLocationId INT = (
    SELECT TOP (1) location_id FROM USER_LOCATION
    WHERE patient_id = @SaraPatientId AND latitude = 30.037800 AND longitude = 31.229400
    ORDER BY location_id
);

-- =====================================================
-- SHORTAGE, RESERVATION, WAITLIST, AND REPORT
-- =====================================================
IF NOT EXISTS (
    SELECT 1 FROM SHORTAGE_MEDICINES
    WHERE medicine_id = @AmoclanId AND resolved_at IS NULL
)
    INSERT INTO SHORTAGE_MEDICINES (medicine_id, severity)
    VALUES (@AmoclanId, N'High');

IF NOT EXISTS (
    SELECT 1 FROM RESERVATION
    WHERE patient_id = @AhmedPatientId
      AND listing_id = @PanadolNileListingId
      AND status = N'Pending'
)
    INSERT INTO RESERVATION (patient_id, listing_id, status)
    VALUES (@AhmedPatientId, @PanadolNileListingId, N'Pending');

DECLARE @AhmedReservationId INT = (
    SELECT TOP (1) reservation_id FROM RESERVATION
    WHERE patient_id = @AhmedPatientId AND listing_id = @PanadolNileListingId
    ORDER BY reservation_id DESC
);

IF NOT EXISTS (
    SELECT 1 FROM WAITLIST
    WHERE patient_id = @SaraPatientId
      AND medicine_id = @AmoclanId
      AND location_id = @SaraLocationId
)
    INSERT INTO WAITLIST (patient_id, medicine_id, location_id, max_radius_miles)
    VALUES (@SaraPatientId, @AmoclanId, @SaraLocationId, 5.00);

IF NOT EXISTS (
    SELECT 1 FROM USER_REPORT
    WHERE patient_id = @AhmedPatientId
      AND reservation_id = @AhmedReservationId
      AND listing_id = @PanadolNileListingId
      AND issue_type = N'Packaging concern'
)
    INSERT INTO USER_REPORT
        (patient_id, reservation_id, listing_id, issue_type, photo_url)
    VALUES
        (@AhmedPatientId, @AhmedReservationId, @PanadolNileListingId,
         N'Packaging concern', N'https://example.com/test-packaging-photo.jpg');

-- SESSION is deliberately not seeded. A real JWT is created when a test
-- account logs in through POST /api/auth/login.

COMMIT TRANSACTION;
PRINT 'MedicineFinder seed data inserted successfully.';

