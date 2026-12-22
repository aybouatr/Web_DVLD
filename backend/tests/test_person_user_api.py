"""HTTP regression tests. Set DVLD_TEST_API_URL to a disposable running API."""
import concurrent.futures
import base64
import datetime
import hashlib
import hmac
import json
import os
import time
import unittest
import urllib.error
import urllib.request
import uuid


@unittest.skipUnless(os.environ.get("DVLD_TEST_API_URL"), "Set DVLD_TEST_API_URL to a disposable API")
class PersonUserApiTests(unittest.TestCase):
    def call(self, method, route, body=None, headers=None):
        data = None if body is None else json.dumps(body).encode()
        request = urllib.request.Request(
            os.environ["DVLD_TEST_API_URL"].rstrip("/") + route,
            data=data, method=method, headers={"Content-Type": "application/json"} | (headers or {}))
        try:
            response = urllib.request.urlopen(request, timeout=30)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            raw = response.read()
            return response.status, json.loads(raw) if raw else None, response.headers

    def person_body(self):
        return {"nationalNo": uuid.uuid4().hex[:16], "firstName": "Amine", "secondName": "Mohamed",
                "thirdName": "Ali", "lastName": "Bennani",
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

    def staff_headers(self):
        if not hasattr(self, "_staff_auth"):
            _, person = self.person()
            credentials, _ = self.user(person["id"])
            tokens = self.login(credentials)
            self._staff_auth = {"Authorization": "Bearer " + tokens["accessToken"]}
        return self._staff_auth

    def list_people(self):
        status, people, _ = self.call("GET", "/api/people",
                                      headers=self.staff_headers())
        self.assertEqual(200, status, people)
        return people

    def cleanup_record(self, route):
        status, response, _ = self.call("DELETE", route)
        self.assertIn(status, (204, 404), response)

    def assert_problem(self, result, status):
        actual_status, body, headers = result
        self.assertEqual(status, actual_status, body)
        self.assertIn("application/problem+json", headers["Content-Type"])
        self.assertEqual(status, body["status"])
        return body

    def assert_status_only(self, result, status):
        actual_status, body, _ = result
        self.assertEqual(status, actual_status, body)
        self.assertIsNone(body)

    def test_framework_errors_keep_status_and_headers(self):
        for route, status in (("/api/auth/me", 401), ("/api/missing-route", 404),
                              ("/api/auth/login", 405)):
            with self.subTest(route=route):
                result = self.call("GET", route)
                self.assertEqual(status, result[0])
                if status == 401:
                    self.assertIn("Bearer", result[2]["WWW-Authenticate"])
                if status == 405:
                    self.assertIn("POST", result[2]["Allow"])

    def test_business_and_validation_errors_keep_endpoint_response_format(self):
        for method, route, body, status in (
                ("GET", "/api/people/2147483647", None, 404),
                ("GET", "/api/users/2147483647", None, 404),
                ("GET", "/api/applications/2147483647", None, 404),
                ("GET", "/api/application-types/2147483647", None, 404),
                ("POST", "/api/auth/login", {}, 400),
                ("POST", "/api/auth/login", {"userName": "missing-user", "password": "Test-password-123"}, 401)):
            with self.subTest(method=method, route=route, status=status):
                headers = self.staff_headers() if route.startswith("/api/application-types") else None
                result = self.call(method, route, body, headers=headers)
                if route.startswith("/api/application-types"):
                    self.assert_status_only(result, status)
                    continue
                problem = self.assert_problem(result, status)
                self.assertEqual(route, problem["instance"])
                self.assertTrue(problem["traceId"])
                if status == 400:
                    self.assertIn("errors", problem)

    def test_person_crud_and_list(self):
        request, person = self.person()
        route = f'/api/people/{person["id"]}'
        status, stored, _ = self.call("GET", route)
        self.assertEqual(200, status)
        self.assertFalse(stored["gender"])
        self.assertEqual("1995-06-15", stored["dateOfBirth"])
        self.assertIsNone(stored["email"])
        self.assertTrue(any(p["id"] == person["id"] for p in self.list_people()))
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
        request.update(personId=other["id"], isActive=False, password="Changed-password-123", role="Admin")
        self.assertEqual(204, self.call("PUT", route, request)[0])
        stored = self.call("GET", route)[1]
        self.assertFalse(stored["isActive"])
        self.assertEqual("Employee", stored["role"])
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

    def registration_body(self):
        return {"person": self.person_body(), "userName": uuid.uuid4().hex,
                "password": "Test-password-123", "isActive": True}

    def test_registration_creates_person_and_user_together(self):
        request = self.registration_body()
        request["role"] = "Admin"
        status, response, headers = self.call("POST", "/api/auth/register", request)
        self.assertEqual(201, status, response)
        self.addCleanup(self.cleanup_record, f'/api/people/{response["personId"]}')
        self.addCleanup(self.cleanup_record, f'/api/users/{response["id"]}')
        self.assertTrue(headers["Location"].endswith(f'/api/users/{response["id"]}'))
        self.assertGreater(response["personId"], 0)
        self.assertEqual("Employee", response["role"])
        self.assertEqual(response["personId"], response["person"]["id"])
        self.assertEqual(request["person"], {k: v for k, v in response["person"].items() if k != "id"})
        self.assertNotIn("password", json.dumps(response).lower())
        self.assertEqual(response, self.call("GET", f'/api/users/{response["id"]}')[1])
        self.assertEqual(200, self.call("POST", "/api/auth/login",
                                       {k: request[k] for k in ("userName", "password")})[0])

    def test_registration_reuses_existing_person_without_overwriting(self):
        person_request, person = self.person()
        request = self.registration_body()
        request["person"] = person_request | {"nationalNo": f' {person_request["nationalNo"]} ',
                                               "firstName": "Changed"}
        status, response, _ = self.call("POST", "/api/auth/register", request)
        self.assertEqual(201, status, response)
        self.addCleanup(self.cleanup_record, f'/api/users/{response["id"]}')
        self.assertEqual(person["id"], response["personId"])
        self.assertEqual(person, response["person"])
        self.assertEqual(person, self.call("GET", f'/api/people/{person["id"]}')[1])

    def test_registration_rejects_duplicate_username_and_person_account(self):
        _, person = self.person()
        user_request, _ = self.user(person["id"])
        request = self.registration_body()
        request["userName"] = f' {user_request["userName"]} '
        self.assert_problem(self.call("POST", "/api/auth/register", request), 409)
        self.assertFalse(any(p["nationalNo"] == request["person"]["nationalNo"]
                             for p in self.list_people()))

        request = self.registration_body()
        request["person"] = {k: v for k, v in person.items() if k != "id"}
        self.assert_problem(self.call("POST", "/api/auth/register", request), 409)

    def test_registration_validates_nested_person_and_user_fields(self):
        request = self.registration_body()
        self.assert_problem(self.call("POST", "/api/auth/register",
                                      {k: v for k, v in request.items() if k != "person"}), 400)
        self.assert_problem(self.call("POST", "/api/auth/register", request | {"person": None}), 400)
        for change in ({"firstName": " "}, {"nationalNo": " "}, {"dateOfBirth": None},
                       {"dateOfBirth": "0001-01-01"}, {"gender": None}, {"email": "invalid-email"},
                       {"nationalityCountryId": 2147483647}):
            with self.subTest(change=change):
                self.assert_problem(self.call("POST", "/api/auth/register",
                                              request | {"person": request["person"] | change}), 400)
        for change in ({"userName": " ab "}, {"password": "short"},
                       {"password": "é" * 37}, {"password": "password\u0000test"}):
            with self.subTest(change=change):
                self.assert_problem(self.call("POST", "/api/auth/register", request | change), 400)
        self.assertFalse(any(p["nationalNo"] == request["person"]["nationalNo"]
                             for p in self.list_people()))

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

    def application_body(self, person_id, user_id):
        status, types, _ = self.call("GET", "/api/application-types", headers=self.staff_headers())
        self.assertEqual(200, status, types)
        self.assertTrue(types, "Initialize the development application type with make db-update")
        return {"applicantPersonId": person_id, "applicationTypeId": types[0]["id"],
                "createdByUserId": user_id, "status": 1}, types[0]

    def test_application_crud_and_type_lookups(self):
        _, person = self.person()
        _, user = self.user(person["id"])
        request, application_type = self.application_body(person["id"], user["id"])
        status, created, headers = self.call("POST", "/api/applications", request)
        self.assertEqual(201, status, created)
        route = f'/api/applications/{created["id"]}'
        self.addCleanup(self.cleanup_record, route)
        self.assertTrue(headers["Location"].endswith(route))
        self.assertEqual(1, created["status"])
        self.assertEqual(application_type["fees"], created["paidFees"])
        self.assertEqual(application_type["title"], created["applicationTypeTitle"])
        self.assertEqual(created["applicationDate"], created["lastStatusDate"])
        self.assertTrue(created["applicationDate"].endswith("Z"))
        self.assertEqual(created, self.call("GET", route)[1])
        self.assertTrue(any(item["id"] == created["id"] for item in self.call("GET", "/api/applications")[1]))
        self.assertEqual(application_type, self.call("GET", f'/api/application-types/{application_type["id"]}',
                                                    headers=self.staff_headers())[1])

        request["status"] = 3
        self.assertEqual(204, self.call("PUT", route, request)[0])
        updated = self.call("GET", route)[1]
        self.assertEqual(3, updated["status"])
        self.assertEqual(created["applicationDate"], updated["applicationDate"])
        self.assertEqual(created["paidFees"], updated["paidFees"])
        self.assertEqual(204, self.call("DELETE", route)[0])
        self.assert_problem(self.call("GET", route), 404)
        self.assertEqual(200, self.call("GET", f'/api/people/{person["id"]}')[0])
        self.assertEqual(200, self.call("GET", f'/api/users/{user["id"]}')[0])

    def test_application_validation_and_failed_update(self):
        _, person = self.person()
        _, user = self.user(person["id"])
        request, _ = self.application_body(person["id"], user["id"])
        for change in ({"applicantPersonId": 0}, {"applicantPersonId": 2147483647},
                       {"applicationTypeId": 0}, {"applicationTypeId": 2147483647},
                       {"createdByUserId": 0}, {"createdByUserId": 2147483647},
                       {"status": 0}, {"status": 2}, {"status": 3}, {"status": 99}):
            with self.subTest(change=change):
                self.assert_problem(self.call("POST", "/api/applications", request | change), 400)

        status, created, _ = self.call("POST", "/api/applications", request)
        self.assertEqual(201, status, created)
        route = f'/api/applications/{created["id"]}'
        self.addCleanup(self.cleanup_record, route)
        self.assert_problem(self.call("PUT", route, request | {"status": 3, "createdByUserId": 2147483647}), 400)
        self.assertEqual(created, self.call("GET", route)[1])
        self.assert_problem(self.call("DELETE", f'/api/users/{user["id"]}'), 409)

    def test_application_missing_records(self):
        request = {"applicantPersonId": 1, "applicationTypeId": 1, "createdByUserId": 1}
        for method in ("GET", "PUT", "DELETE"):
            with self.subTest(method=method):
                self.assert_problem(self.call(method, "/api/applications/2147483647",
                                              request if method == "PUT" else None), 404)
        self.assert_status_only(self.call("GET", "/api/application-types/2147483647", headers=self.staff_headers()), 404)
        self.assertEqual(404, self.call("GET", "/api/applications/invalid")[0])

    def test_application_types_require_staff_and_reject_employee_edits(self):
        self.assert_status_only(self.call("GET", "/api/application-types"), 401)
        self.assert_status_only(self.call("GET", "/api/application-types/1"), 401)
        status, types, _ = self.call("GET", "/api/application-types", headers=self.staff_headers())
        self.assertEqual(200, status, types)
        self.assertEqual(list(range(1, 8)), [item["id"] for item in types])
        original = types[0]
        update = {"title": "Unauthorized edit", "fees": 1}
        self.assert_status_only(self.call("PUT", "/api/application-types/1", update), 401)
        self.assert_status_only(self.call("PUT", "/api/application-types/1", update,
                                          headers=self.staff_headers()), 403)
        self.assertEqual(original, self.call("GET", "/api/application-types/1", headers=self.staff_headers())[1])
        self.assertEqual(405, self.call("POST", "/api/application-types", update)[0])
        self.assertEqual(405, self.call("DELETE", "/api/application-types/1")[0])

    @unittest.skipUnless(os.environ.get("DVLD_TEST_ADMIN_USER") and os.environ.get("DVLD_TEST_ADMIN_PASSWORD"),
                         "Set DVLD_TEST_ADMIN_USER and DVLD_TEST_ADMIN_PASSWORD for admin type-management checks")
    def test_application_types_admin_update_preserves_paid_fees_and_validates_input(self):
        status, tokens, _ = self.call("POST", "/api/auth/login",
                                      {"userName": os.environ["DVLD_TEST_ADMIN_USER"],
                                       "password": os.environ["DVLD_TEST_ADMIN_PASSWORD"]})
        self.assertEqual(200, status, tokens)
        auth = {"Authorization": "Bearer " + tokens["accessToken"]}
        route = "/api/application-types/1"
        status, original, _ = self.call("GET", route, headers=auth)
        self.assertEqual(200, status, original)
        self.addCleanup(self.restore_type, route, {"title": original["title"], "fees": original["fees"]}, auth)

        _, person = self.person()
        _, user = self.user(person["id"])
        application_request, _ = self.application_body(person["id"], user["id"])
        status, old_application, _ = self.call("POST", "/api/applications", application_request)
        self.assertEqual(201, status, old_application)
        self.addCleanup(self.cleanup_record, f'/api/applications/{old_application["id"]}')

        update = {"title": "  Updated service title  ", "fees": 7.1234}
        self.assertEqual(204, self.call("PUT", route, update, headers=auth)[0])
        changed = self.call("GET", route, headers=auth)[1]
        self.assertEqual("Updated service title", changed["title"])
        self.assertEqual(update["fees"], changed["fees"])
        self.assertEqual(old_application["paidFees"],
                         self.call("GET", f'/api/applications/{old_application["id"]}')[1]["paidFees"])

        _, other = self.person()
        status, new_application, _ = self.call("POST", "/api/applications",
                                               application_request | {"applicantPersonId": other["id"]})
        self.assertEqual(201, status, new_application)
        self.addCleanup(self.cleanup_record, f'/api/applications/{new_application["id"]}')
        self.assertEqual(update["fees"], new_application["paidFees"])
        for invalid in ({}, {"title": " "}, {"title": "a" * 151, "fees": 1},
                        {"title": "Valid", "fees": None}, {"title": "Valid", "fees": -1},
                        {"title": "Valid", "fees": 100000000}, {"title": "Valid", "fees": 1.00001}):
            with self.subTest(invalid=invalid):
                self.assert_status_only(self.call("PUT", route, invalid, headers=auth), 400)
        self.assertEqual(changed, self.call("GET", route, headers=auth)[1])
        self.assert_status_only(self.call("PUT", "/api/application-types/2147483647", update, headers=auth), 404)

    def restore_type(self, route, body, headers):
        status, response, _ = self.call("PUT", route, body, headers=headers)
        self.assertEqual(204, status, response)

    def login(self, user):
        status, tokens, headers = self.call("POST", "/api/auth/login",
                                            {"userName": user["userName"], "password": user["password"]})
        self.assertEqual(200, status, tokens)
        self.assertIn("no-store", headers["Cache-Control"])
        self.assertEqual({"accessToken", "refreshToken"}, set(tokens))
        encoded = tokens["accessToken"].split(".")[1]
        claims = json.loads(base64.urlsafe_b64decode(encoded + "=" * (-len(encoded) % 4)))
        self.assertEqual("Employee", claims["http://schemas.microsoft.com/ws/2008/06/identity/claims/role"])
        return tokens

    def test_auth_login_refresh_logout(self):
        _, person = self.person()
        request, user = self.user(person["id"])
        self.assertEqual(401, self.call("GET", "/api/auth/me")[0])
        self.assertEqual(401, self.call("GET", "/api/auth/me", headers={"Authorization": "Bearer invalid"})[0])
        tokens = self.login(request | {"userName": " " + request["userName"] + " "})
        auth = {"Authorization": "Bearer " + tokens["accessToken"]}
        status, current, _ = self.call("GET", "/api/auth/me", headers=auth)
        self.assertEqual(200, status, current)
        self.assertEqual(user, current)

        parts = tokens["accessToken"].split(".")
        parts[2] = ("A" if parts[2][0] != "A" else "B") + parts[2][1:]
        self.assertEqual(401, self.call("GET", "/api/auth/me",
                                       headers={"Authorization": "Bearer " + ".".join(parts)})[0])

        status, refreshed, _ = self.call("POST", "/api/auth/refresh", {"refreshToken": tokens["refreshToken"]})
        self.assertEqual(200, status, refreshed)
        self.assertEqual({"accessToken", "refreshToken"}, set(refreshed))
        self.assertNotEqual(tokens["refreshToken"], refreshed["refreshToken"])
        self.assertNotEqual(tokens["accessToken"], refreshed["accessToken"])
        self.assert_problem(self.call("POST", "/api/auth/refresh", {"refreshToken": tokens["refreshToken"]}), 401)
        for _ in range(2):
            self.assertEqual(204, self.call("POST", "/api/auth/logout", {"refreshToken": refreshed["refreshToken"]})[0])
        self.assert_problem(self.call("POST", "/api/auth/refresh", {"refreshToken": refreshed["refreshToken"]}), 401)
        # Logout revokes the refresh token; the short-lived access token still works.
        self.assertEqual(200, self.call("GET", "/api/auth/me", headers=auth)[0])

    def test_auth_rejects_credentials_inactive_and_deleted_users(self):
        _, person = self.person()
        request, user = self.user(person["id"])
        tokens = self.login(request)
        credentials = {"userName": request["userName"], "password": request["password"]}
        wrong = self.assert_problem(self.call("POST", "/api/auth/login", credentials | {"password": "Wrong-password-123"}), 401)
        missing = self.assert_problem(self.call("POST", "/api/auth/login", credentials | {"userName": "missing-" + uuid.uuid4().hex[:20]}), 401)
        self.assertEqual(wrong["detail"], missing["detail"])
        self.assertEqual(204, self.call("PUT", f'/api/users/{user["id"]}', request | {"isActive": False})[0])
        inactive = self.assert_problem(self.call("POST", "/api/auth/login", credentials), 401)
        self.assertEqual(wrong["detail"], inactive["detail"])
        auth = {"Authorization": "Bearer " + tokens["accessToken"]}
        self.assertEqual(401, self.call("GET", "/api/auth/me", headers=auth)[0])
        self.assert_problem(self.call("POST", "/api/auth/refresh", {"refreshToken": tokens["refreshToken"]}), 401)
        self.assertEqual(204, self.call("DELETE", f'/api/users/{user["id"]}')[0])
        self.assertEqual(401, self.call("GET", "/api/auth/me", headers=auth)[0])
        self.assert_problem(self.call("POST", "/api/auth/refresh", {"refreshToken": tokens["refreshToken"]}), 401)

    def test_auth_request_validation(self):
        for body in ({}, {"userName": "amine"}, {"password": "Test-password-123"},
                     {"userName": "amine", "password": "short"}):
            with self.subTest(body=body):
                self.assert_problem(self.call("POST", "/api/auth/login", body), 400)
        for route in ("refresh", "logout"):
            for token in (None, "", "short", "A" * 65):
                with self.subTest(route=route, token=token):
                    self.assert_problem(self.call("POST", "/api/auth/" + route, {"refreshToken": token}), 400)
        self.assert_problem(self.call("POST", "/api/auth/refresh", {"refreshToken": "!" * 64}), 401)

    def test_auth_concurrent_refresh_has_one_winner(self):
        _, person = self.person()
        request, _ = self.user(person["id"])
        tokens = self.login(request)
        with concurrent.futures.ThreadPoolExecutor(max_workers=2) as executor:
            results = list(executor.map(
                lambda _: self.call("POST", "/api/auth/refresh", {"refreshToken": tokens["refreshToken"]}), range(2)))
        self.assertEqual([200, 401], sorted(result[0] for result in results), results)
        winner = next(result[1] for result in results if result[0] == 200)
        self.assertEqual(200, self.call("POST", "/api/auth/refresh", {"refreshToken": winner["refreshToken"]})[0])

    @unittest.skipUnless(os.environ.get("DVLD_TEST_JWT_SIGNING_KEY"),
                         "Set DVLD_TEST_JWT_SIGNING_KEY to verify signed invalid JWT claims")
    def test_auth_rejects_invalid_jwt_claims(self):
        _, person = self.person()
        request, _ = self.user(person["id"])
        token = self.login(request)["accessToken"]
        header, encoded, _ = token.split(".")
        payload = json.loads(base64.urlsafe_b64decode(encoded + "=" * (-len(encoded) % 4)))

        def sign(claims):
            body = base64.urlsafe_b64encode(json.dumps(claims).encode()).decode().rstrip("=")
            message = (header + "." + body).encode()
            signature = hmac.new(os.environ["DVLD_TEST_JWT_SIGNING_KEY"].encode(), message, hashlib.sha256).digest()
            return message.decode() + "." + base64.urlsafe_b64encode(signature).decode().rstrip("=")

        def current_user(claims):
            return self.call("GET", "/api/auth/me", headers={"Authorization": "Bearer " + sign(claims)})

        self.assertEqual(200, current_user(payload)[0], "Test signing key must match the API signing key")
        for change in ({"iss": "wrong-issuer"}, {"aud": "wrong-audience"}, {"exp": 1, "nbf": 0},
                       {"nbf": int(time.time()) + 3600, "exp": int(time.time()) + 7200},
                       {"sub": "invalid"}, {"sub": "2147483647"}, {"sub": "0"}):
            with self.subTest(change=change):
                self.assertEqual(401, current_user(payload | change)[0])

    def test_swagger_documents_both_features(self):
        status, swagger, _ = self.call("GET", "/swagger/v1/swagger.json")
        self.assertEqual(200, status)
        self.assertIn("Bearer", swagger["components"]["securitySchemes"])
        self.assertEqual([{"Bearer": []}], swagger["paths"]["/api/auth/me"]["get"]["security"])
        for route in ("login", "refresh", "logout"):
            self.assertFalse(swagger["paths"]["/api/auth/" + route]["post"].get("security"))
        for feature in ("people", "users", "applications"):
            self.assertTrue({"get", "post"}.issubset(swagger["paths"][f"/api/{feature}"]))
            self.assertTrue({"get", "put", "delete"}.issubset(swagger["paths"][f"/api/{feature}/{{id}}"]))
        for route, operations in swagger["paths"].items():
            for method, operation in operations.items():
                if method in ("get", "post", "put", "delete", "patch"):
                    with self.subTest(route=route, method=method):
                        self.assertIn("500", operation["responses"])


if __name__ == "__main__":
    unittest.main()
