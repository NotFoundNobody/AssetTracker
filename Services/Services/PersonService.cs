using AssetTracker.Data;
using Core.DTO;
using Core.Entities;
using Core.Interfaces;
using Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Services
{
    public class PersonService(
        AppDbContext context,
        ILogger<PersonService> logger) : IPersonService
    {
        public async Task<List<PersonDto>?> GetPersonList(Person Person)
        {
            try
            {
                if (Person == null)
                    return null;

                // The super admin person is hidden from the list.
                var adminPersonIds = await context.Users
                    .Where(u => u.Username == "admin")
                    .Select(u => u.PersonID)
                    .ToListAsync();

                return await context.Persons
                    .Where(x => x.PersonID != Person.PersonID &&
                                !x.IsDeleted &&
                                !adminPersonIds.Contains(x.PersonID))
                    .Select(x => new PersonDto
                    {
                        PersonID = x.PersonID,
                        FirstName = x.FirstName,
                        LastName = x.LastName,
                        NationaleCode = x.NationaleCode,
                        CellPhone = x.CellPhone
                    })
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to load person list.");
                return null;
            }
        }

        public async Task<ServiceResult> ValidatePerson(
            PersonDto personDto, bool isEdit)
        {
            try
            {
                // Accept Persian/Arabic digits and missing leading zeros.
                if (personDto != null)
                {
                    personDto.NationaleCode =
                        NormalizeNationalCode(personDto.NationaleCode);
                    personDto.CellPhone =
                        NormalizeDigits(personDto.CellPhone);
                }

                if (personDto == null ||
                    string.IsNullOrWhiteSpace(personDto.FirstName) ||
                    string.IsNullOrWhiteSpace(personDto.LastName))
                {
                    return ServiceResult.Fail(
                        "First name and last name are required.");
                }

                // Legacy codes stay editable: only a changed
                // national code must pass the checksum.
                bool codeUnchanged = isEdit &&
                    await context.Persons.IgnoreQueryFilters().AnyAsync(x =>
                        x.PersonID == personDto.PersonID &&
                        x.NationaleCode == personDto.NationaleCode);

                if (!codeUnchanged &&
                    !IsValidNationalCode(personDto.NationaleCode))
                {
                    return ServiceResult.Fail(
                        "National code is not valid (10 digits).");
                }

                bool phoneUnchanged = isEdit &&
                    await context.Persons.IgnoreQueryFilters().AnyAsync(x =>
                        x.PersonID == personDto.PersonID &&
                        x.CellPhone == personDto.CellPhone);

                if (!phoneUnchanged &&
                    !IsValidCellPhone(personDto.CellPhone))
                {
                    return ServiceResult.Fail(
                        "Cell phone is not valid (11 digits, starts with 09).");
                }

                Guid? selfId = isEdit ? personDto.PersonID : null;

                if (await context.Persons.AnyAsync(x =>
                        x.NationaleCode == personDto.NationaleCode &&
                        x.PersonID != selfId))
                {
                    return ServiceResult.Fail(
                        "A person with this national code already exists.");
                }

                if (await context.Persons.AnyAsync(x =>
                        x.CellPhone == personDto.CellPhone &&
                        x.PersonID != selfId))
                {
                    return ServiceResult.Fail(
                        "A person with this cell phone already exists.");
                }

                return ServiceResult.Ok();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Person validation failed.");
                return ServiceResult.Fail(
                    "Validation failed. Check the log for details.");
            }
        }

        // Persian and Arabic digits become ASCII digits.
        private static string? NormalizeDigits(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return value;

            var chars = value.Trim().Select(c =>
                c >= '۰' && c <= '۹' ? (char)('0' + c - '۰') :
                c >= '٠' && c <= '٩' ? (char)('0' + c - '٠') : c);

            return new string(chars.ToArray());
        }

        private static string? NormalizeNationalCode(string? value)
        {
            string? code = NormalizeDigits(value);

            // Codes stored without leading zeros are padded back.
            if (code != null && code.Length is >= 8 and < 10 &&
                code.All(char.IsDigit))
            {
                code = code.PadLeft(10, '0');
            }

            return code;
        }

        // Iranian national code checksum.
        private static bool IsValidNationalCode(string? code)
        {
            if (string.IsNullOrWhiteSpace(code) || code.Length != 10)
                return false;

            if (!code.All(char.IsDigit))
                return false;

            if (code.All(c => c == code[0]))
                return false;

            int sum = 0;
            for (int i = 0; i < 9; i++)
                sum += (code[i] - '0') * (10 - i);

            int remainder = sum % 11;
            int check = code[9] - '0';

            return remainder < 2
                ? check == remainder
                : check == 11 - remainder;
        }

        private static bool IsValidCellPhone(string? phone)
        {
            return !string.IsNullOrWhiteSpace(phone)
                && phone.Length == 11
                && phone.StartsWith("09")
                && phone.All(char.IsDigit);
        }

        public async Task<bool> DeletePerson(Guid? personId)
        {
            try
            {
                if (!CurrentUserContext.Has("Person.Delete"))
                    return false;

                var person = await context.Persons
                    .FirstOrDefaultAsync(
                        x => x.PersonID == personId && !x.IsDeleted);

                if (person == null)
                    return false;

                // Delete only when every related record is deleted.
                bool hasActiveTransaction = await context.Transactions
                    .IgnoreQueryFilters()
                    .AnyAsync(t => t.PersonID == personId && !t.IsDeleted);

                bool hasActiveUser = await context.Users
                    .IgnoreQueryFilters()
                    .AnyAsync(u => u.PersonID == personId && !u.IsDeleted);

                if (hasActiveTransaction || hasActiveUser)
                {
                    logger.LogWarning(
                        "Delete blocked, active related records. Id={PersonId}",
                        personId);
                    return false;
                }

                person.IsDeleted = true;
                await context.SaveChangesAsync();

                logger.LogInformation(
                    "Person deleted. Id={PersonId}", personId);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex, "Failed to delete person {PersonId}.", personId);
                return false;
            }
        }

        public async Task<bool> UpdatePerson(PersonDto personDto)
        {
            try
            {
                if (!CurrentUserContext.Has("Person.Edit"))
                    return false;

                var person = await context.Persons
                    .FirstOrDefaultAsync(x =>
                        x.PersonID == personDto.PersonID && !x.IsDeleted);

                if (person == null)
                    return false;

                var validation = await ValidatePerson(personDto, true);
                if (!validation.Success)
                    return false;

                person.FirstName = personDto.FirstName!;
                person.LastName = personDto.LastName!;
                person.NationaleCode = personDto.NationaleCode!;
                person.CellPhone = personDto.CellPhone!;

                await context.SaveChangesAsync();

                logger.LogInformation(
                    "Person updated. Id={PersonId}", personDto.PersonID);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex, "Failed to update person {PersonId}.",
                    personDto?.PersonID);
                return false;
            }
        }

        public async Task<bool> AddPerson(PersonDto personDto)
        {
            try
            {
                if (!CurrentUserContext.Has("Person.Create"))
                    return false;

                if (personDto == null)
                    return false;

                var validation = await ValidatePerson(personDto, false);
                if (!validation.Success)
                    return false;

                var person = new Person
                {
                    FirstName = personDto.FirstName!,
                    LastName = personDto.LastName!,
                    NationaleCode = personDto.NationaleCode!,
                    CellPhone = personDto.CellPhone!
                };

                await context.Persons.AddAsync(person);
                await context.SaveChangesAsync();

                logger.LogInformation(
                    "Person added. Id={PersonId}", person.PersonID);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to add person.");
                return false;
            }
        }
    }
}
