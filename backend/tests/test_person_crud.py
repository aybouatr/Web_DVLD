"""HTTP integration tests for an API connected to a disposable, seeded database.

Run with DVLD_TEST_API_URL=http://localhost:5185 python3 -m unittest discover -s backend/tests -v
Set DVLD_TEST_REFERENCED_PERSON_ID=1 to also test deletion blocked by seeded relationships.
"""

import concurrent.futures
import json
import os
import unittest
import urllib.error
import urllib.request
import uuid


class PersonCrudTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.base_url = os.environ.get("DVLD_TEST_API_URL", "").rstrip("/")
        if not cls.base_url:
            raise unittest.SkipTest("Set DVLD_TEST_API_URL to a disposable test API instance.")

    def setUp(self):
        self.created_ids = []
        self.person = {
            "nationalNo": "TEST-" + uuid.uuid4().hex[:12],
            "firstName": "Amine",
            "lastName": "Bennani",
            "dateOfBirth": "1995-06-15",
            "address": "10 Test Street",
            "gender": True,
            "email": "amine@example.test",
            "phone": "0612345678",
            "nationalityCountryId": 1,
            "imagePath": None,
        }

    def tearDown(self):
        for person_id in self.created_ids:
            status, _, _ = self.request("DELETE", f"/api/people/{person_id}")
            self.assertIn(status, (204, 404), "Could not clean up a test person.")

    def request(self, method, path, payload=None, raw=None):
        data = raw if raw is not None else (json.dumps(payload).encode() if payload is not None else None)
        request = urllib.request.Request(
            self.base_url + path,
            data=data,
            method=method,
            headers={"Content-Type": "application/json", "Accept": "application/json"},
        )
        try:
            response = urllib.request.urlopen(request, timeout=15)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            body = response.read()
            return response.status, json.loads(body) if body else None, response.headers

    def create(self, **changes):
        payload = self.person | changes
        status, body, headers = self.request("POST", "/api/people", payload)
        self.assertEqual(status, 201, body)
        self.created_ids.append(body["id"])
        self.assertTrue(headers["Location"].endswith(f'/api/people/{body["id"]}'))
        return body

    def assert_problem(self, status, body, headers, expected_status):
        self.assertEqual(status, expected_status, body)
        self.assertEqual(body["status"], expected_status)
        self.assertIn("application/problem+json", headers["Content-Type"])

    def test_create_read_update_delete_round_trip(self):
        created = self.create()
        path = f'/api/people/{created["id"]}'
        self.assertGreater(created["id"], 5)
        self.assertEqual(created, self.person | {"id": created["id"]})

        status, body, _ = self.request("GET", path)
        self.assertEqual(status, 200)
        self.assertEqual(body, created)

        updated = self.person | {
            "firstName": "Updated",
            "phone": "0698765432",
            "email": None,
            "imagePath": "/images/person.png",
            "gender": False,
            "nationalityCountryId": 2,
            "dateOfBirth": "2000-02-29",
        }
        status, body, _ = self.request("PUT", path, updated)
        self.assertEqual(status, 204, body)
        self.assertIsNone(body)

        status, body, _ = self.request("GET", path)
        self.assertEqual(status, 200)
        self.assertEqual(body, updated | {"id": created["id"]})

        self.assertEqual(self.request("DELETE", path)[0], 204)
        self.assert_problem(*self.request("GET", path), 404)
        self.assert_problem(*self.request("DELETE", path), 404)

    def test_existing_seed_rows_and_gender_conversion(self):
        status, male, _ = self.request("GET", "/api/people/1")
        self.assertEqual(status, 200)
        self.assertIs(male["gender"], True)
        self.assertEqual(male["dateOfBirth"], "1990-04-12")
        self.assertIsNone(male["imagePath"])

        status, female, _ = self.request("GET", "/api/people/2")
        self.assertEqual(status, 200)
        self.assertIs(female["gender"], False)

    def test_missing_person(self):
        path = "/api/people/2147483647"
        for method, payload in (("GET", None), ("PUT", self.person), ("DELETE", None)):
            with self.subTest(method=method):
                self.assert_problem(*self.request(method, path, payload), 404)

    def test_required_fields(self):
        required_fields = (
            "nationalNo", "firstName", "lastName", "dateOfBirth",
            "address", "gender", "phone", "nationalityCountryId",
        )
        for field in required_fields:
            with self.subTest(field=field):
                payload = self.person.copy()
                del payload[field]
                self.assert_problem(*self.request("POST", "/api/people", payload), 400)

    def test_invalid_field_values(self):
        invalid_values = {
            "nationalNo": "X" * 21,
            "firstName": "X" * 21,
            "lastName": "   ",
            "address": "X" * 501,
            "phone": "X" * 21,
            "email": "invalid-email",
            "imagePath": "X" * 251,
            "nationalityCountryId": 0,
            "gender": "male",
        }
        for field, value in invalid_values.items():
            with self.subTest(field=field):
                self.assert_problem(
                    *self.request("POST", "/api/people", self.person | {field: value}), 400)

    def test_invalid_birth_dates(self):
        for value in ("2999-01-01", "0001-01-01", "2000-02-30", "not-a-date", None):
            with self.subTest(date=value):
                self.assert_problem(
                    *self.request("POST", "/api/people", self.person | {"dateOfBirth": value}), 400)

    def test_unknown_country(self):
        self.assert_problem(*self.request(
            "POST", "/api/people", self.person | {"nationalityCountryId": 2147483647}), 400)

    def test_duplicate_national_number(self):
        self.create()
        self.assert_problem(*self.request("POST", "/api/people", self.person), 409)
        self.assert_problem(*self.request(
            "POST", "/api/people", self.person | {"nationalNo": f' {self.person["nationalNo"]} '}), 409)

    def test_update_cannot_take_another_persons_national_number(self):
        first = self.create()
        second = self.create(nationalNo="TEST-" + uuid.uuid4().hex[:12])
        path = f'/api/people/{second["id"]}'
        self.assert_problem(*self.request("PUT", path, self.person), 409)
        self.assertEqual(self.request("GET", path)[1], second)
        self.assertEqual(self.request("GET", f'/api/people/{first["id"]}')[1], first)

    def test_invalid_update_leaves_existing_values_unchanged(self):
        created = self.create()
        path = f'/api/people/{created["id"]}'
        payload = self.person | {"firstName": "Changed", "nationalityCountryId": 2147483647}
        self.assert_problem(*self.request("PUT", path, payload), 400)
        self.assertEqual(self.request("GET", path)[1], created)

    def test_optional_fields_can_be_omitted_and_false_gender_is_valid(self):
        payload = self.person.copy()
        del payload["email"]
        del payload["imagePath"]
        payload["gender"] = False
        status, body, _ = self.request("POST", "/api/people", payload)
        self.assertEqual(status, 201, body)
        self.created_ids.append(body["id"])
        self.assertIs(body["gender"], False)
        self.assertIsNone(body["email"])
        self.assertIsNone(body["imagePath"])

    def test_strings_are_trimmed(self):
        created = self.create(firstName=" Amine ", phone=" 0612345678 ", imagePath="   ")
        self.assertEqual(created["firstName"], "Amine")
        self.assertEqual(created["phone"], "0612345678")
        self.assertIsNone(created["imagePath"])

    def test_concurrent_duplicate_creates(self):
        with concurrent.futures.ThreadPoolExecutor(max_workers=4) as executor:
            results = list(executor.map(
                lambda _: self.request("POST", "/api/people", self.person), range(4)))
        for status, body, _ in results:
            if status == 201:
                self.created_ids.append(body["id"])
        self.assertEqual(sorted(result[0] for result in results), [201, 409, 409, 409])

    def test_malformed_json(self):
        self.assert_problem(*self.request("POST", "/api/people", raw=b"{invalid"), 400)

    def test_exactly_four_person_endpoints_in_swagger(self):
        status, document, _ = self.request("GET", "/swagger/v1/swagger.json")
        self.assertEqual(status, 200)
        endpoints = {
            (path, method)
            for path, methods in document["paths"].items()
            if path.startswith("/api/people")
            for method in methods
        }
        self.assertEqual(endpoints, {
            ("/api/people", "post"),
            ("/api/people/{id}", "get"),
            ("/api/people/{id}", "put"),
            ("/api/people/{id}", "delete"),
        })

    @unittest.skipUnless(os.environ.get("DVLD_TEST_REFERENCED_PERSON_ID"), "No referenced test person configured.")
    def test_cannot_delete_person_referenced_by_other_records(self):
        path = f'/api/people/{os.environ["DVLD_TEST_REFERENCED_PERSON_ID"]}'
        self.assert_problem(*self.request("DELETE", path), 409)
        self.assertEqual(self.request("GET", path)[0], 200)


if __name__ == "__main__":
    unittest.main()
