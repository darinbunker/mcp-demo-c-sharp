-- Create the demo schema
CREATE SCHEMA IF NOT EXISTS demo;

-- Create tickets table
CREATE TABLE demo.tickets (
    id SERIAL PRIMARY KEY,
    key VARCHAR(10) UNIQUE NOT NULL,
    summary TEXT NOT NULL,
    description TEXT,
    status VARCHAR(20) NOT NULL,
    created_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP
);

-- Create release_notes table
CREATE TABLE demo.release_notes (
    id SERIAL PRIMARY KEY,
    version VARCHAR(20) NOT NULL,
    content TEXT,
    released_at TIMESTAMP WITH TIME ZONE
);

-- Seed tickets
INSERT INTO demo.tickets (key, summary, description, status) VALUES
('DEMO-101', 'Initial project setup', 'Set up the basic infrastructure for the MCP demo repository.', 'Done'),
('DEMO-102', 'Implement tool handlers', 'Add tool handlers for Jira and Postgres integrations.', 'In Progress'),
('DEMO-103', 'Document auth flow', 'Write a guide on how to configure JWT/OAuth for the MCP server.', 'Todo'),
('DEMO-104', 'Add sample queries', 'Provide useful SQL queries for database inspection tools.', 'Todo');

-- Seed release notes
INSERT INTO demo.release_notes (version, content, released_at) VALUES
('0.1.0', 'Initial alpha release with core MCP protocol support.', '2026-04-01 10:00:00+00'),
('0.2.0', 'Added Postgres integration and tool progress reporting.', '2026-04-10 14:30:00+00');
