-- ============================================
-- Simple E-Commerce Database Schema
-- ============================================

-- Users / Customers
CREATE TABLE users (
    id            SERIAL PRIMARY KEY,
    name          VARCHAR(100)  NOT NULL,
    email         VARCHAR(150)  UNIQUE NOT NULL,
    password_hash VARCHAR(255),           -- NULL for SSO-only accounts
    phone         VARCHAR(20),
    avatar_url    VARCHAR(500),
    email_verified    BOOLEAN   NOT NULL DEFAULT FALSE,
    email_verified_at TIMESTAMP,
    created_at    TIMESTAMP     DEFAULT CURRENT_TIMESTAMP,
    updated_at    TIMESTAMP     DEFAULT CURRENT_TIMESTAMP,
    deleted_at    TIMESTAMP                -- soft delete
);

-- Linked SSO / OAuth accounts (a user can link Google, Facebook, etc.)
CREATE TABLE oauth_accounts (
    id               SERIAL PRIMARY KEY,
    user_id          INT NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    provider         VARCHAR(30) NOT NULL,     -- 'google', 'facebook', 'apple', ...
    provider_user_id VARCHAR(255) NOT NULL,    -- the 'sub' from Google, etc.
    access_token     VARCHAR(500),
    refresh_token    VARCHAR(500),
    token_expires_at TIMESTAMP,
    created_at       TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    UNIQUE (provider, provider_user_id)
);

-- Email verification tokens (also reusable for password reset if you add a 'type' use case)
CREATE TABLE email_verification_tokens (
    id         SERIAL PRIMARY KEY,
    user_id    INT NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    token      VARCHAR(255) NOT NULL UNIQUE,
    expires_at TIMESTAMP NOT NULL,
    used_at    TIMESTAMP,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Shipping / Billing addresses (a user can have several)
CREATE TABLE addresses (
    id          SERIAL PRIMARY KEY,
    user_id     INT NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    label       VARCHAR(50),           -- e.g. 'Home', 'Office'
    line1       VARCHAR(255) NOT NULL,
    line2       VARCHAR(255),
    city        VARCHAR(100) NOT NULL,
    state       VARCHAR(100),
    postal_code VARCHAR(20),
    country     VARCHAR(100) NOT NULL,
    is_default  BOOLEAN DEFAULT FALSE
);

-- Product categories (supports nesting via parent_id)
CREATE TABLE categories (
    id         SERIAL PRIMARY KEY,
    name       VARCHAR(100) NOT NULL,
    parent_id  INT REFERENCES categories(id),
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    deleted_at TIMESTAMP     -- soft delete
);

-- Products
CREATE TABLE products (
    id          SERIAL PRIMARY KEY,
    category_id INT REFERENCES categories(id),
    name        VARCHAR(200) NOT NULL,
    description TEXT,
    price       DECIMAL(10,2) NOT NULL,
    sku         VARCHAR(50) UNIQUE,
    stock_qty   INT NOT NULL DEFAULT 0,
    is_active   BOOLEAN DEFAULT TRUE,
    attributes  JSONB,          -- flexible specs, e.g. {"color":"red","size":"M"}
    search_vector tsvector GENERATED ALWAYS AS (
        setweight(to_tsvector('english', coalesce(name, '')), 'A') ||
        setweight(to_tsvector('english', coalesce(description, '')), 'B')
    ) STORED,                   -- auto-updated full-text search column
    created_at  TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updated_at  TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    deleted_at  TIMESTAMP          -- soft delete
);
CREATE TABLE product_images (
    id         SERIAL PRIMARY KEY,
    product_id INT NOT NULL REFERENCES products(id) ON DELETE CASCADE,
    url        VARCHAR(500) NOT NULL,
    sort_order INT DEFAULT 0
);

-- Shopping cart (one active cart per user)
CREATE TABLE cart_items (
    id         SERIAL PRIMARY KEY,
    user_id    INT NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    product_id INT NOT NULL REFERENCES products(id),
    quantity   INT NOT NULL DEFAULT 1,
    added_at   TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    UNIQUE (user_id, product_id)
);

-- Orders
CREATE TABLE orders (
    id                SERIAL PRIMARY KEY,
    user_id           INT NOT NULL REFERENCES users(id),
    shipping_address_id INT REFERENCES addresses(id),
    status            VARCHAR(20) NOT NULL DEFAULT 'pending',
                       -- pending, paid, shipped, delivered, cancelled
    total_amount      DECIMAL(10,2) NOT NULL,
    created_at        TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Order line items (snapshot of product price at purchase time)
CREATE TABLE order_items (
    id          SERIAL PRIMARY KEY,
    order_id    INT NOT NULL REFERENCES orders(id) ON DELETE CASCADE,
    product_id  INT NOT NULL REFERENCES products(id),
    quantity    INT NOT NULL,
    unit_price  DECIMAL(10,2) NOT NULL
);

-- Payments
CREATE TABLE payments (
    id             SERIAL PRIMARY KEY,
    order_id       INT NOT NULL REFERENCES orders(id) ON DELETE CASCADE,
    method         VARCHAR(30) NOT NULL,   -- card, paypal, bank_transfer, etc.
    amount         DECIMAL(10,2) NOT NULL,
    status         VARCHAR(20) NOT NULL DEFAULT 'pending',
                    -- pending, completed, failed, refunded
    transaction_ref VARCHAR(100),
    paid_at        TIMESTAMP
);

-- ============================================
-- JWT session management
-- ============================================
-- Access tokens are stateless JWTs (short-lived, e.g. 15 min) and are NOT stored here.
-- Refresh tokens ARE stored so they can be revoked, rotated, and tied to a device/session.

CREATE TABLE refresh_tokens (
    id              SERIAL PRIMARY KEY,
    user_id         INT NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    token_hash      VARCHAR(255) NOT NULL UNIQUE,  -- store SHA-256 hash, never the raw token
    device_name     VARCHAR(100),                  -- e.g. 'Chrome on Windows', 'iPhone 15'
    ip_address      INET,
    user_agent      VARCHAR(255),
    issued_at       TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    expires_at      TIMESTAMP NOT NULL,
    revoked_at      TIMESTAMP,                     -- set on logout / manual revoke
    replaced_by_id  INT REFERENCES refresh_tokens(id), -- rotation chain (old -> new token)
    last_used_at    TIMESTAMP
);
CREATE INDEX idx_refresh_tokens_user ON refresh_tokens(user_id);
CREATE INDEX idx_refresh_tokens_active
    ON refresh_tokens(user_id)
    WHERE revoked_at IS NULL;

-- Blacklist for revoking a still-valid access token before its natural expiry
-- (e.g. on password change, account suspension, or "log out everywhere").
-- Check this table by JWT 'jti' claim on every authenticated request.
CREATE TABLE token_blacklist (
    jti        VARCHAR(255) PRIMARY KEY,   -- the JWT's unique ID claim
    user_id    INT NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    expires_at TIMESTAMP NOT NULL,         -- copy of the JWT's own expiry
    reason     VARCHAR(100),               -- 'logout', 'password_change', 'suspicious_activity'
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX idx_token_blacklist_user ON token_blacklist(user_id);
-- Cleanup: periodically DELETE FROM token_blacklist WHERE expires_at < now();
-- (safe to hard-delete here -- no audit value once the JWT itself has expired)

-- ============================================
-- Roles (RBAC)
-- ============================================
CREATE TABLE roles (
    id          SERIAL PRIMARY KEY,
    name        VARCHAR(50) UNIQUE NOT NULL,   -- 'customer', 'admin', 'seller', ...
    description VARCHAR(255),
    created_at  TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Many-to-many: a user can hold multiple roles (e.g. customer + seller)
CREATE TABLE user_roles (
    user_id     INT NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    role_id     INT NOT NULL REFERENCES roles(id) ON DELETE CASCADE,
    assigned_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (user_id, role_id)
);
CREATE INDEX idx_user_roles_role ON user_roles(role_id);

-- Seed the common defaults
INSERT INTO roles (name, description) VALUES
    ('customer', 'Can browse, purchase, and review products'),
    ('seller',   'Can manage own product listings and orders'),
    ('admin',    'Full access to manage the platform');

-- Product reviews
CREATE TABLE reviews (
    id         SERIAL PRIMARY KEY,
    product_id INT NOT NULL REFERENCES products(id) ON DELETE CASCADE,
    user_id    INT NOT NULL REFERENCES users(id),
    rating     SMALLINT NOT NULL CHECK (rating BETWEEN 1 AND 5),
    comment    TEXT,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    deleted_at TIMESTAMP     -- soft delete (e.g. moderation takedown)
);

-- Useful B-tree indexes
CREATE INDEX idx_products_category ON products(category_id);
CREATE INDEX idx_orders_user ON orders(user_id);
CREATE INDEX idx_order_items_order ON order_items(order_id);
CREATE INDEX idx_reviews_product ON reviews(product_id);
CREATE INDEX idx_oauth_accounts_user ON oauth_accounts(user_id);
CREATE INDEX idx_email_verification_user ON email_verification_tokens(user_id);

-- ============================================
-- Audit log (generic, applies to any table via trigger)
-- ============================================
CREATE TABLE audit_log (
    id          BIGSERIAL PRIMARY KEY,
    table_name  VARCHAR(50)  NOT NULL,
    record_id   INT          NOT NULL,
    action      VARCHAR(10)  NOT NULL,   -- INSERT, UPDATE, DELETE
    old_data    JSONB,                   -- row before change (NULL for INSERT)
    new_data    JSONB,                   -- row after change (NULL for DELETE)
    changed_by  INT REFERENCES users(id),-- set via app (e.g. SET LOCAL app.user_id)
    changed_at  TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX idx_audit_log_table_record ON audit_log(table_name, record_id);
CREATE INDEX idx_audit_log_data ON audit_log USING GIN (old_data, new_data);

-- Generic trigger function: logs INSERT / UPDATE / DELETE on any table it's attached to
CREATE OR REPLACE FUNCTION fn_audit_trigger() RETURNS TRIGGER AS $$
DECLARE
    v_user_id INT;
BEGIN
    -- App should run: SET LOCAL app.current_user_id = '<id>'; before each write
    BEGIN
        v_user_id := current_setting('app.current_user_id', true)::INT;
    EXCEPTION WHEN OTHERS THEN
        v_user_id := NULL;
    END;

    IF TG_OP = 'INSERT' THEN
        INSERT INTO audit_log(table_name, record_id, action, new_data, changed_by)
        VALUES (TG_TABLE_NAME, NEW.id, 'INSERT', to_jsonb(NEW), v_user_id);
        RETURN NEW;
    ELSIF TG_OP = 'UPDATE' THEN
        INSERT INTO audit_log(table_name, record_id, action, old_data, new_data, changed_by)
        VALUES (TG_TABLE_NAME, NEW.id, 'UPDATE', to_jsonb(OLD), to_jsonb(NEW), v_user_id);
        RETURN NEW;
    ELSIF TG_OP = 'DELETE' THEN
        INSERT INTO audit_log(table_name, record_id, action, old_data, changed_by)
        VALUES (TG_TABLE_NAME, OLD.id, 'DELETE', to_jsonb(OLD), v_user_id);
        RETURN OLD;
    END IF;
    RETURN NULL;
END;
$$ LANGUAGE plpgsql;

-- Attach to the tables you want tracked
CREATE TRIGGER trg_audit_users
    AFTER INSERT OR UPDATE OR DELETE ON users
    FOR EACH ROW EXECUTE FUNCTION fn_audit_trigger();

CREATE TRIGGER trg_audit_products
    AFTER INSERT OR UPDATE OR DELETE ON products
    FOR EACH ROW EXECUTE FUNCTION fn_audit_trigger();

CREATE TRIGGER trg_audit_orders
    AFTER INSERT OR UPDATE OR DELETE ON orders
    FOR EACH ROW EXECUTE FUNCTION fn_audit_trigger();

CREATE TRIGGER trg_audit_payments
    AFTER INSERT OR UPDATE OR DELETE ON payments
    FOR EACH ROW EXECUTE FUNCTION fn_audit_trigger();

CREATE TRIGGER trg_audit_roles
    AFTER INSERT OR UPDATE OR DELETE ON roles
    FOR EACH ROW EXECUTE FUNCTION fn_audit_trigger();

-- user_roles has a composite PK (user_id, role_id), so it can't reuse fn_audit_trigger()
-- as-is (that function assumes a single `id` column). This variant uses user_id as the
-- record_id, since role grants/revokes are tracked per-user -- which is what matters
-- for a security audit trail (privilege escalation, accidental de-admin, etc).
CREATE OR REPLACE FUNCTION fn_audit_user_roles_trigger() RETURNS TRIGGER AS $$
DECLARE
    v_user_id INT;
BEGIN
    BEGIN
        v_user_id := current_setting('app.current_user_id', true)::INT;
    EXCEPTION WHEN OTHERS THEN
        v_user_id := NULL;
    END;

    IF TG_OP = 'INSERT' THEN
        INSERT INTO audit_log(table_name, record_id, action, new_data, changed_by)
        VALUES ('user_roles', NEW.user_id, 'INSERT', to_jsonb(NEW), v_user_id);
        RETURN NEW;
    ELSIF TG_OP = 'DELETE' THEN
        INSERT INTO audit_log(table_name, record_id, action, old_data, changed_by)
        VALUES ('user_roles', OLD.user_id, 'DELETE', to_jsonb(OLD), v_user_id);
        RETURN OLD;
    END IF;
    RETURN NULL;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_audit_user_roles
    AFTER INSERT OR DELETE ON user_roles   -- no UPDATE: role grants are add/remove, not edited in place
    FOR EACH ROW EXECUTE FUNCTION fn_audit_user_roles_trigger();

-- ============================================
-- Soft delete helpers
-- ============================================
-- Convention: application code should filter with `WHERE deleted_at IS NULL`
-- instead of DELETE FROM ... Below are partial indexes to keep those queries fast,
-- and a couple of example views for convenience.

CREATE INDEX idx_users_active ON users(id) WHERE deleted_at IS NULL;
CREATE INDEX idx_products_active ON products(id) WHERE deleted_at IS NULL;
CREATE INDEX idx_categories_active ON categories(id) WHERE deleted_at IS NULL;

CREATE VIEW active_users AS
    SELECT * FROM users WHERE deleted_at IS NULL;

CREATE VIEW active_products AS
    SELECT * FROM products WHERE deleted_at IS NULL;

-- Optional: auto-stamp updated_at on any UPDATE (attach to users/products/categories/reviews)
CREATE OR REPLACE FUNCTION fn_set_updated_at() RETURNS TRIGGER AS $$
BEGIN
    NEW.updated_at = CURRENT_TIMESTAMP;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_users_updated_at BEFORE UPDATE ON users
    FOR EACH ROW EXECUTE FUNCTION fn_set_updated_at();
CREATE TRIGGER trg_products_updated_at BEFORE UPDATE ON products
    FOR EACH ROW EXECUTE FUNCTION fn_set_updated_at();
CREATE TRIGGER trg_categories_updated_at BEFORE UPDATE ON categories
    FOR EACH ROW EXECUTE FUNCTION fn_set_updated_at();
CREATE TRIGGER trg_reviews_updated_at BEFORE UPDATE ON reviews
    FOR EACH ROW EXECUTE FUNCTION fn_set_updated_at();
-- ============================================

-- 1. Full-text search over product name + description
--    Enables fast queries like:
--    SELECT * FROM products WHERE search_vector @@ to_tsquery('english', 'wireless & headphones');
CREATE INDEX idx_products_search_vector ON products USING GIN (search_vector);

-- 2. JSONB attributes lookup (e.g. filter by {"color":"red"})
--    Enables queries like:
--    SELECT * FROM products WHERE attributes @> '{"color":"red"}';
CREATE INDEX idx_products_attributes ON products USING GIN (attributes);

-- 3. (Optional) Trigram GIN index for fuzzy/typo-tolerant search on product name
--    Requires the pg_trgm extension:
--    CREATE EXTENSION IF NOT EXISTS pg_trgm;
--    CREATE INDEX idx_products_name_trgm ON products USING GIN (name gin_trgm_ops);
--    Enables queries like:
--    SELECT * FROM products WHERE name ILIKE '%wireles%';  -- fast even with typos