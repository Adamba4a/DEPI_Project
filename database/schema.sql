-- =====================================================
-- MEDICINE FINDER DATABASE
-- COMPLETE DATABASE CREATION SCRIPT
-- SQL SERVER / SSMS
-- =====================================================

-- Run this script after selecting the target database in SSMS.

-- =====================================================
-- 1. INGREDIENT
-- =====================================================
CREATE TABLE INGREDIENT (
    ingredient_id INT IDENTITY(1,1) PRIMARY KEY,
    ingredient_name NVARCHAR(255) NOT NULL UNIQUE
);

-- =====================================================
-- 2. MEDICINE
-- =====================================================
CREATE TABLE MEDICINE (
    medicine_id INT IDENTITY(1,1) PRIMARY KEY,
    name NVARCHAR(255) NOT NULL,
    brand_name NVARCHAR(255),
    ingredient_id INT,
    dosage_strength NVARCHAR(100),
    route NVARCHAR(100),
    dosage_form NVARCHAR(100),
    CONSTRAINT FK_MEDICINE_INGREDIENT
        FOREIGN KEY (ingredient_id)
        REFERENCES INGREDIENT(ingredient_id)
);

-- =====================================================
-- 3. PROVIDER
-- =====================================================
CREATE TABLE PROVIDER (
    provider_id INT IDENTITY(1,1) PRIMARY KEY,
    name NVARCHAR(255) NOT NULL,
    city NVARCHAR(100),
    address NVARCHAR(500),
    latitude DECIMAL(9,6),
    longitude DECIMAL(9,6),
    is_closed BIT DEFAULT 0
);

-- =====================================================
-- 4. PROVIDER_WORKING_HOURS
-- =====================================================
CREATE TABLE PROVIDER_WORKING_HOURS (
    working_hours_id INT IDENTITY(1,1) PRIMARY KEY,
    provider_id INT NOT NULL,
    day_of_week TINYINT NOT NULL,
    open_time TIME,
    close_time TIME,
    is_closed BIT DEFAULT 0,
    CONSTRAINT FK_WORKING_HOURS_PROVIDER
        FOREIGN KEY (provider_id)
        REFERENCES PROVIDER(provider_id),
    CONSTRAINT CK_WORKING_HOURS_DAY
        CHECK (day_of_week BETWEEN 1 AND 7),
    CONSTRAINT UQ_PROVIDER_WORKING_DAY
        UNIQUE (provider_id, day_of_week)
);

-- =====================================================
-- 5. PATIENT
-- =====================================================
CREATE TABLE PATIENT (
    patient_id INT IDENTITY(1,1) PRIMARY KEY,
    name NVARCHAR(255) NOT NULL,
    username_email NVARCHAR(255) NOT NULL UNIQUE,
    password_hash NVARCHAR(255) NOT NULL,
    age INT,
    chronic_diseases NVARCHAR(MAX),
    CONSTRAINT CK_PATIENT_AGE
        CHECK (age IS NULL OR age >= 0)
);

-- =====================================================
-- 6. ALTERNATIVE
-- =====================================================
CREATE TABLE ALTERNATIVE (
    alternative_id INT IDENTITY(1,1) PRIMARY KEY,
    medicine_id INT NOT NULL,
    alt_medicine_id INT NOT NULL,
    CONSTRAINT FK_ALTERNATIVE_MEDICINE
        FOREIGN KEY (medicine_id)
        REFERENCES MEDICINE(medicine_id),
    CONSTRAINT FK_ALTERNATIVE_ALT_MEDICINE
        FOREIGN KEY (alt_medicine_id)
        REFERENCES MEDICINE(medicine_id),
    CONSTRAINT CK_ALTERNATIVE_NOT_SELF
        CHECK (medicine_id <> alt_medicine_id),
    CONSTRAINT UQ_ALTERNATIVE
        UNIQUE (medicine_id, alt_medicine_id)
);

-- =====================================================
-- 7. SHORTAGE_MEDICINES
-- =====================================================
CREATE TABLE SHORTAGE_MEDICINES (
    shortage_id INT IDENTITY(1,1) PRIMARY KEY,
    medicine_id INT NOT NULL,
    detected_at DATETIME2 DEFAULT SYSDATETIME(),
    resolved_at DATETIME2,
    severity NVARCHAR(50),
    CONSTRAINT FK_SHORTAGE_MEDICINE
        FOREIGN KEY (medicine_id)
        REFERENCES MEDICINE(medicine_id)
);

-- =====================================================
-- 8. LISTING
-- =====================================================
CREATE TABLE LISTING (
    listing_id INT IDENTITY(1,1) PRIMARY KEY,
    medicine_id INT NOT NULL,
    provider_id INT NOT NULL,
    Price DECIMAL(10,2) NOT NULL,
    stock_quantity INT NOT NULL DEFAULT 0,
    is_available BIT DEFAULT 1,
    CONSTRAINT FK_LISTING_MEDICINE
        FOREIGN KEY (medicine_id)
        REFERENCES MEDICINE(medicine_id),
    CONSTRAINT FK_LISTING_PROVIDER
        FOREIGN KEY (provider_id)
        REFERENCES PROVIDER(provider_id),
    CONSTRAINT CK_LISTING_PRICE
        CHECK (Price >= 0),
    CONSTRAINT CK_LISTING_STOCK
        CHECK (stock_quantity >= 0)
);

-- =====================================================
-- 9. SESSION
-- =====================================================
CREATE TABLE [SESSION] (
    session_id INT IDENTITY(1,1) PRIMARY KEY,
    patient_id INT NOT NULL,
    jwt_token NVARCHAR(MAX) NOT NULL,
    created_at DATETIME2 DEFAULT SYSDATETIME(),
    expires_at DATETIME2 NOT NULL,
    CONSTRAINT FK_SESSION_PATIENT
        FOREIGN KEY (patient_id)
        REFERENCES PATIENT(patient_id)
);

-- =====================================================
-- 10. USER_LOCATION
-- =====================================================
CREATE TABLE USER_LOCATION (
    location_id INT IDENTITY(1,1) PRIMARY KEY,
    patient_id INT NOT NULL,
    latitude DECIMAL(9,6) NOT NULL,
    longitude DECIMAL(9,6) NOT NULL,
    recorded_at DATETIME2 DEFAULT SYSDATETIME(),
    CONSTRAINT FK_USER_LOCATION_PATIENT
        FOREIGN KEY (patient_id)
        REFERENCES PATIENT(patient_id)
);

-- =====================================================
-- 11. STOCK_HISTORY
-- =====================================================
CREATE TABLE STOCK_HISTORY (
    stock_id INT IDENTITY(1,1) PRIMARY KEY,
    listing_id INT NOT NULL,
    quantity INT NOT NULL,
    change_type NVARCHAR(50),
    recorded_at DATETIME2 DEFAULT SYSDATETIME(),
    CONSTRAINT FK_STOCK_HISTORY_LISTING
        FOREIGN KEY (listing_id)
        REFERENCES LISTING(listing_id),
    CONSTRAINT CK_STOCK_HISTORY_QUANTITY
        CHECK (quantity >= 0)
);

-- =====================================================
-- 12. RESERVATION
-- =====================================================
CREATE TABLE RESERVATION (
    reservation_id INT IDENTITY(1,1) PRIMARY KEY,
    patient_id INT NOT NULL,
    listing_id INT NOT NULL,
    status NVARCHAR(50) NOT NULL DEFAULT 'Pending',
    reserved_at DATETIME2 DEFAULT SYSDATETIME(),
    CONSTRAINT FK_RESERVATION_PATIENT
        FOREIGN KEY (patient_id)
        REFERENCES PATIENT(patient_id),
    CONSTRAINT FK_RESERVATION_LISTING
        FOREIGN KEY (listing_id)
        REFERENCES LISTING(listing_id)
);

-- =====================================================
-- 13. WAITLIST
-- =====================================================
CREATE TABLE WAITLIST (
    waitlist_id INT IDENTITY(1,1) PRIMARY KEY,
    patient_id INT NOT NULL,
    medicine_id INT NOT NULL,
    location_id INT NOT NULL,
    max_radius_miles DECIMAL(10,2),
    created_at DATETIME2 DEFAULT SYSDATETIME(),
    CONSTRAINT FK_WAITLIST_PATIENT
        FOREIGN KEY (patient_id)
        REFERENCES PATIENT(patient_id),
    CONSTRAINT FK_WAITLIST_MEDICINE
        FOREIGN KEY (medicine_id)
        REFERENCES MEDICINE(medicine_id),
    CONSTRAINT FK_WAITLIST_LOCATION
        FOREIGN KEY (location_id)
        REFERENCES USER_LOCATION(location_id),
    CONSTRAINT CK_WAITLIST_RADIUS
        CHECK (max_radius_miles IS NULL OR max_radius_miles >= 0)
);

-- =====================================================
-- 14. USER_REPORT
-- =====================================================
CREATE TABLE USER_REPORT (
    report_id INT IDENTITY(1,1) PRIMARY KEY,
    patient_id INT NOT NULL,
    reservation_id INT NULL,
    listing_id INT NOT NULL,
    issue_type NVARCHAR(100) NOT NULL,
    photo_url NVARCHAR(1000),
    reported_at DATETIME2 DEFAULT SYSDATETIME(),
    CONSTRAINT FK_USER_REPORT_PATIENT
        FOREIGN KEY (patient_id)
        REFERENCES PATIENT(patient_id),
    CONSTRAINT FK_USER_REPORT_RESERVATION
        FOREIGN KEY (reservation_id)
        REFERENCES RESERVATION(reservation_id),
    CONSTRAINT FK_USER_REPORT_LISTING
        FOREIGN KEY (listing_id)
        REFERENCES LISTING(listing_id)
);

-- =====================================================
-- DATABASE CREATION COMPLETED
-- =====================================================
PRINT 'All 14 tables created successfully!';
