using Core.DTO;
using Core.Entities;
using Core.Models;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Core.Interfaces
{
    public interface IPersonService
    {
        Task<List<PersonDto>?> GetPersonList(Person Person);
        Task<ServiceResult> ValidatePerson(PersonDto personDto, bool isEdit);
        Task<bool> DeletePerson(Guid? personId);
        Task<bool> UpdatePerson(PersonDto personDto);
        Task<bool> AddPerson(PersonDto personDto);
    }
}
