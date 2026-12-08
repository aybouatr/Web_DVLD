"""HTTP regression tests. Set DVLD_TEST_API_URL to a disposable running API."""
import concurrent.futures
import datetime
import json
import os
import unittest
import urllib.error
import urllib.request
import uuid


@unittest.skipUnless(os.environ.get("DVLD_TEST_API_URL"), "Set DVLD_TEST_API_URL to a disposable API")
class PersonUserApiTests(unittest.TestCase):
    def call(self, method, route, body=None):
        data = None if body is None else json.dumps(body).encode()
        request = urllib.request.Request(
            os.environ["DVLD_TEST_API_URL"].rstrip("/") + route,
            data=data, method=method, headers={"Content-Type": "application/json"})
        try:
            response = urllib.request.urlopen(request, timeout=30)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            raw = response.read()
            return response.status, json.loads(raw) if raw else None, response.headers

    def person_body(self):
        return {"nationalNo": uuid.uuid4().hex[:16], "firstName": "Amine", "lastName": "Bennani",
                "dateOfBirth": "1995-06-15", "gender": False, "address": "10 Example Street",
                "phone": "0612345678", "email": None, "imagePath": None, "nationalityCountryId": 1}

    def person(self):
        body = self.person_body()
        status, response, headers = self.call("POST", "/api/people", body)
        self.assertEqual(201, status, response)
        self.assertTrue(headers["Location"].endswith(f'/api/people/{response["id"]}'))
        self.addCleanup(self.cleanup_record, f'/api/people/{response["id"]}')
        return body, response

    def user_body(self, person_id):
        return {"personId": person_id, "userName": uuid.uuid4().hex,
                "password": "Test-password-123", "isActive": True}

    def user(self, person_id):
        body = self.user_body(person_id)
        status, response, headers = self.call("POST", "/api/users", body)
        self.assertEqual(201, status, response)
        self.assertTrue(headers["Location"].endswith(f'/api/users/{response["id"]}'))
        self.addCleanup(self.cleanup_record, f'/api/users/{response["id"]}')
        return body, response

    def cleanup_record(self, route):
        status, response, _ = self.call("DELETE", route)
        self.assertIn(status, (204, 404), response)

    def assert_problem(self, result, status):
        actual_status, body, headers = result
        self.assertEqual(status, actual_status, body)
        self.assertIn("application/problem+json", headers["Content-Type"])
        self.assertEqual(status, body["status"])
        return body

    def test_person_crud_and_list(self):
        request, person = self.person()
        route = f'/api/people/{person["id"]}'
        status, stored, _ = self.call("GET", route)
        self.assertEqual(200, status)
        self.assertFalse(stored["gender"])
        self.assertEqual("1995-06-15", stored["dateOfBirth"])
        self.assertIsNone(stored["email"])
        self.assertTrue(any(p["id"] == person["id"] for p in self.call("GET", "/api/people")[1]))
        request.update(address="Updated street", gender=True)
        self.assertEqual(204, self.call("PUT", route, request)[0])
        self.assertEqual("Updated street", self.call("GET", route)[1]["address"])
        self.assertTrue(self.call("GET", route)[1]["gender"])
        self.assertEqual(204, self.call("DELETE", route)[0])
        self.assert_problem(self.call("GET", route), 404)

    def test_user_crud_with_person_reassignment_and_no_credentials(self):
        _, person = self.person()
        _, other = self.person()
        request, user = self.user(person["id"])
        route = f'/api/users/{user["id"]}'
        stored = self.call("GET", route)[1]
        self.assertEqual(person, stored["person"])
        self.assertNotIn("password", json.dumps(stored).lower())
        listed = next(u for u in self.call("GET", "/api/users")[1] if u["id"] == user["id"])
        self.assertEqual(person["id"], listed["person"]["id"])
        request.update(personId=other["id"], isActive=False, password="Changed-password-123")
        self.assertEqual(204, self.call("PUT", route, request)[0])
        stored = self.call("GET", route)[1]
        self.assertFalse(stored["isActive"])
        self.assertEqual(other["id"], stored["person"]["id"])
        self.assertEqual(204, self.call("DELETE", route)[0])
        self.assert_problem(self.call("GET", route), 404)
        self.assertEqual(200, self.call("GET", f'/api/people/{person["id"]}')[0])
        self.assertEqual(200, self.call("GET", f'/api/people/{other["id"]}')[0])

    def test_person_validation(self):
        for change in ({"gender": None}, {"dateOfBirth": None}, {"dateOfBirth": "0001-01-01"},
                       {"dateOfBirth": str(datetime.date.today() + datetime.timedelta(days=2))},
                       {"nationalityCountryId": 0}, {"nationalityCountryId": 2147483647},
                       {"nationalNo": None}, {"nationalNo": " "}, {"nationalNo": "a" * 21},
                       {"firstName": None}, {"firstName": " "}, {"firstName": "a" * 21},
                       {"lastName": None}, {"lastName": " "}, {"lastName": "a" * 21},
                       {"address": None}, {"address": " "}, {"address": "a" * 501},
                       {"phone": None}, {"phone": " "}, {"phone": "1" * 21},
                       {"email": "invalid-email"}, {"email": "a@@example.test"},
                       {"email": "@example.test"}, {"email": "a@"},
                       {"email": "a" * 49 + "@b"}, {"imagePath": "a" * 251}):
            with self.subTest(change=change):
                self.assert_problem(self.call("POST", "/api/people", self.person_body() | change), 400)

    def test_user_validation(self):
        _, person = self.person()
        for change in ({"password": None}, {"password": ""}, {"password": "short"},
                       {"password": "        "}, {"password": "a" * 73},
                       {"userName": None}, {"userName": ""}, {"userName": "   "},
                       {"userName": "ab"}, {"userName": " ab "}, {"userName": "a" * 41},
                       {"personId": 0}, {"personId": -1}, {"personId": 2147483647},
                       {"password": "é" * 37}, {"password": "password\u0000test"}):
            with self.subTest(change=change):
                self.assert_problem(self.call("POST", "/api/users", self.user_body(person["id"]) | change), 400)

    def test_duplicate_national_number(self):
        request, _ = self.person()
        request["nationalNo"] = f' {request["nationalNo"]} '
        self.assert_problem(self.call("POST", "/api/people", request), 409)

    def test_duplicate_user_name_and_person(self):
        _, person = self.person()
        _, other = self.person()
        request, _ = self.user(person["id"])
        self.assert_problem(self.call("POST", "/api/users", request | {"personId": other["id"]}), 409)
        self.assert_problem(self.call("POST", "/api/users", self.user_body(person["id"])), 409)

    def test_invalid_update_keeps_existing_values(self):
        _, person = self.person()
        request, user = self.user(person["id"])
        route = f'/api/users/{user["id"]}'
        self.assert_problem(self.call("PUT", route, request | {"personId": 2147483647, "userName": "changed"}), 400)
        self.assertEqual(request["userName"], self.call("GET", route)[1]["userName"])

    def test_referenced_person_cannot_be_deleted(self):
        _, person = self.person()
        _, user = self.user(person["id"])
        self.assert_problem(self.call("DELETE", f'/api/people/{person["id"]}'), 409)
        self.assertEqual(204, self.call("DELETE", f'/api/users/{user["id"]}')[0])
        self.assertEqual(204, self.call("DELETE", f'/api/people/{person["id"]}')[0])

    def test_missing_user_operations(self):
        for method in ("GET", "PUT", "DELETE"):
            with self.subTest(method=method):
                self.assert_problem(self.call(method, "/api/users/2147483647",
                                             self.user_body(1) if method == "PUT" else None), 404)
        self.assertEqual(404, self.call("GET", "/api/users/invalid")[0])
        self.assertEqual(404, self.call("GET", "/api/users/-1")[0])

    def test_concurrent_duplicate_user_names(self):
        people = [self.person()[1] for _ in range(2)]
        name = uuid.uuid4().hex
        bodies = [self.user_body(p["id"]) | {"userName": name} for p in people]
        with concurrent.futures.ThreadPoolExecutor(max_workers=2) as executor:
            results = list(executor.map(lambda body: self.call("POST", "/api/users", body), bodies))
        for result in results:
            if result[0] == 201:
                self.addCleanup(self.cleanup_record, f'/api/users/{result[1]["id"]}')
        self.assertEqual([201, 409], sorted(r[0] for r in results))
        self.assert_problem(next(r for r in results if r[0] == 409), 409)

    def test_concurrent_accounts_for_same_person(self):
        _, person = self.person()
        bodies = [self.user_body(person["id"]) for _ in range(2)]
        with concurrent.futures.ThreadPoolExecutor(max_workers=2) as executor:
            results = list(executor.map(lambda body: self.call("POST", "/api/users", body), bodies))
        for result in results:
            if result[0] == 201:
                self.addCleanup(self.cleanup_record, f'/api/users/{result[1]["id"]}')
        self.assertEqual([201, 409], sorted(r[0] for r in results))
        self.assert_problem(next(r for r in results if r[0] == 409), 409)

    def test_swagger_documents_both_features(self):
        status, swagger, _ = self.call("GET", "/swagger/v1/swagger.json")
        self.assertEqual(200, status)
        for feature in ("people", "users"):
            self.assertTrue({"get", "post"}.issubset(swagger["paths"][f"/api/{feature}"]))
            self.assertTrue({"get", "put", "delete"}.issubset(swagger["paths"][f"/api/{feature}/{{id}}"]))


if __name__ == "__main__":
    unittest.main()
