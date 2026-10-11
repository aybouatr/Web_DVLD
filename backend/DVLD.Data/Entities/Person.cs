using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;



namespace DVLD.Data.Entities
{
    public class Person
    {
       
        public int Id { get; set; }
        public string NationalNO { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public DateTime DateOfBirth { get; set; } = DateTime.MinValue;
        public string Address { get; set; } = string.Empty;
        public bool Gender { get; set; } // true for male, false for female
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public int FK_NationalityCountry { get; set; } 
        public string ImagePath { get; set; } = string.Empty;

        
    }
}