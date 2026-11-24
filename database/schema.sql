-- ============================================================
-- MedicineFinder — Full Database Schema (MySQL)
-- Generated from ER Diagram — Database-first approach
-- The database team will provide the actual migration.
-- This file is here as reference for the backend team.
-- ============================================================

CREATE DATABASE IF NOT EXISTS medicine_finder
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;

USE medicine_finder;

-- ─── ACTIVE_INGREDIENT ──────────────────────────────────
CREATE TABLE active_ingredient (
    ingredient_id   INT             PRIMARY KEY AUTO_INCREMENT,
    name            VARCHAR(255)    NOT NULL
);

-- ─── MEDICINE ───────────────────────────────────────────
CREATE TABLE medicine (
    medicine_id     INT             PRIMARY KEY AUTO_INCREMENT,
    name            VARCHAR(255)    NOT NULL,
    brand_name      VARCHAR(255),
    ingredient_id   INT,
    dosage_strength VARCHAR(100),
    route           VARCHAR(100),
    dosage_form     VARCHAR(100),
    FOREIGN KEY (ingredient_id) REFERENCES active_ingredient(ingredient_id)
);

-- ─── PROVIDER (Pharmacy) ────────────────────────────────
CREATE TABLE provider (
    provider_id     INT             PRIMARY KEY AUTO_INCREMENT,
    name            VARCHAR(255)    NOT NULL,
    city            VARCHAR(255),
    address         VARCHAR(500),
    latitude        DECIMAL(10,7),
    longitude       DECIMAL(10,7)
);

-- ─── OPERATING_HOURS ────────────────────────────────────
CREATE TABLE operating_hours (
    hours_id        INT             PRIMARY KEY AUTO_INCREMENT,
    provider_id     INT             NOT NULL,
    day_of_week     INT             NOT NULL,
    open_time       TIME            NOT NULL,
    close_time      TIME            NOT NULL,
    FOREIGN KEY (provider_id) REFERENCES provider(provider_id)
);

-- ─── LISTING ────────────────────────────────────────────
CREATE TABLE listing (
    listing_id      INT             PRIMARY KEY AUTO_INCREMENT,
    medicine_id     INT             NOT NULL,
    price           DECIMAL(10,2),
    provider_id     INT             NOT NULL,
    FOREIGN KEY (medicine_id) REFERENCES medicine(medicine_id),
    FOREIGN KEY (provider_id) REFERENCES provider(provider_id)
);

-- ─── ALTERNATIVE ────────────────────────────────────────
CREATE TABLE alternative (
    alternative_id  INT             PRIMARY KEY AUTO_INCREMENT,
    medicine_id     INT             NOT NULL,
    alt_medicine_id INT             NOT NULL,
    FOREIGN KEY (medicine_id)     REFERENCES medicine(medicine_id),
    FOREIGN KEY (alt_medicine_id) REFERENCES medicine(medicine_id)
);

-- ─── PATIENT ────────────────────────────────────────────
CREATE TABLE patient (
    patient_id      INT             PRIMARY KEY AUTO_INCREMENT,
    name            VARCHAR(255)    NOT NULL,
    username        VARCHAR(255)    NOT NULL UNIQUE,
    password_hash   VARCHAR(255)    NOT NULL,
    age             INT,
    chronic_diseases TEXT
);

-- ─── SHORTAGE_PREDICTIONS ───────────────────────────────
CREATE TABLE shortage_predictions (
    shortage_id     INT             PRIMARY KEY AUTO_INCREMENT,
    medicine_id     INT             NOT NULL,
    detected_at     DATETIME,
    resolved_at     DATETIME,
    severity        VARCHAR(50),
    FOREIGN KEY (medicine_id) REFERENCES medicine(medicine_id)
);

-- ─── PRICE_OBSERVATION ──────────────────────────────────
CREATE TABLE price_observation (
    price_id        INT             PRIMARY KEY AUTO_INCREMENT,
    listing_id      INT             NOT NULL,
    price           DECIMAL(10,2)   NOT NULL,
    datetime        DATETIME        NOT NULL,
    FOREIGN KEY (listing_id) REFERENCES listing(listing_id)
);

-- ─── AVAILABILITY_OBSERVATION ───────────────────────────
CREATE TABLE availability_observation (
    availability_id INT             PRIMARY KEY AUTO_INCREMENT,
    listing_id      INT             NOT NULL,
    is_available    BOOLEAN         NOT NULL,
    observed_at     DATETIME        NOT NULL,
    FOREIGN KEY (listing_id) REFERENCES listing(listing_id)
);

-- ─── STOCK_HISTORY ──────────────────────────────────────
CREATE TABLE stock_history (
    stock_id        INT             PRIMARY KEY AUTO_INCREMENT,
    listing_id      INT             NOT NULL,
    quantity        INT             NOT NULL,
    change_type     VARCHAR(50)     NOT NULL,
    recorded_at     DATETIME        NOT NULL,
    FOREIGN KEY (listing_id) REFERENCES listing(listing_id)
);

-- ─── RESERVATION ────────────────────────────────────────
CREATE TABLE reservation (
    reservation_id  INT             PRIMARY KEY AUTO_INCREMENT,
    patient_id      INT             NOT NULL,
    listing_id      INT             NOT NULL,
    reserved_at     DATETIME        NOT NULL,
    FOREIGN KEY (patient_id) REFERENCES patient(patient_id),
    FOREIGN KEY (listing_id) REFERENCES listing(listing_id)
);

-- ─── SESSION ────────────────────────────────────────────
CREATE TABLE session (
    session_id      INT             PRIMARY KEY AUTO_INCREMENT,
    patient_id      INT             NOT NULL,
    jwt_token       TEXT            NOT NULL,
    created_at      DATETIME        NOT NULL,
    expires_at      DATETIME        NOT NULL,
    FOREIGN KEY (patient_id) REFERENCES patient(patient_id)
);

-- ─── USER_LOCATION ──────────────────────────────────────
CREATE TABLE user_location (
    location_id     INT             PRIMARY KEY AUTO_INCREMENT,
    patient_id      INT             NOT NULL,
    latitude        DECIMAL(10,7)   NOT NULL,
    longitude       DECIMAL(10,7)   NOT NULL,
    recorded_at     DATETIME        NOT NULL,
    FOREIGN KEY (patient_id) REFERENCES patient(patient_id)
);

-- ─── ISSUE_REPORT ───────────────────────────────────────
CREATE TABLE issue_report (
    report_id       INT             PRIMARY KEY AUTO_INCREMENT,
    patient_id      INT             NOT NULL,
    reservation_id  INT,
    listable        BOOLEAN,
    issue_type      VARCHAR(100)    NOT NULL,
    plain_set       TEXT,
    reported_at     DATETIME        NOT NULL,
    FOREIGN KEY (patient_id)    REFERENCES patient(patient_id),
    FOREIGN KEY (reservation_id) REFERENCES reservation(reservation_id)
);

-- ─── WAITLIST ───────────────────────────────────────────
CREATE TABLE waitlist (
    waitlist_id     INT             PRIMARY KEY AUTO_INCREMENT,
    patient_id      INT             NOT NULL,
    medicine_id     INT             NOT NULL,
    location_id     INT,
    max_radius_miles DECIMAL(10,2),
    created_at      DATETIME        NOT NULL,
    FOREIGN KEY (patient_id)  REFERENCES patient(patient_id),
    FOREIGN KEY (medicine_id) REFERENCES medicine(medicine_id),
    FOREIGN KEY (location_id) REFERENCES user_location(location_id)
);
