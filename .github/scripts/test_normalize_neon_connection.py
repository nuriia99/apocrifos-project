import unittest

from normalize_neon_connection import normalize_neon_connection_string


class NormalizeNeonConnectionStringTests(unittest.TestCase):
    def test_converts_neon_url_to_npgsql_format(self) -> None:
        url = (
            "postgresql://neondb_owner:npg_secret%21@ep-test-pooler.eu-central-1.aws.neon.tech"
            "/neondb?sslmode=require&channel_binding=require"
        )

        result = normalize_neon_connection_string(url)

        self.assertEqual(
            result,
            "Host=ep-test-pooler.eu-central-1.aws.neon.tech;Port=5432;Database=neondb;"
            "Username=neondb_owner;Password=npg_secret!;SSL Mode=require;"
            "Channel Binding=require",
        )

    def test_defaults_port_and_sslmode(self) -> None:
        result = normalize_neon_connection_string(
            "postgres://user:pass@db.example.test/app"
        )

        self.assertEqual(
            result,
            "Host=db.example.test;Port=5432;Database=app;Username=user;Password=pass;"
            "SSL Mode=require",
        )

    def test_accepts_a_quoted_or_prefixed_neon_url(self) -> None:
        url = "postgresql://user:pass@ep-test.neon.tech/neondb?sslmode=require"

        self.assertEqual(
            normalize_neon_connection_string(f'"{url}"'),
            "Host=ep-test.neon.tech;Port=5432;Database=neondb;Username=user;"
            "Password=pass;SSL Mode=require",
        )
        self.assertEqual(
            normalize_neon_connection_string(f"psql '{url}'"),
            "Host=ep-test.neon.tech;Port=5432;Database=neondb;Username=user;"
            "Password=pass;SSL Mode=require",
        )

    def test_keeps_key_value_connection_string_unchanged(self) -> None:
        value = "Host=db.example.test;Database=app;Username=user;Password=pass"

        self.assertEqual(normalize_neon_connection_string(value), value)

    def test_rejects_empty_or_incomplete_url(self) -> None:
        with self.assertRaises(ValueError):
            normalize_neon_connection_string("  ")

        with self.assertRaises(ValueError):
            normalize_neon_connection_string("postgresql://localhost/app")


if __name__ == "__main__":
    unittest.main()
