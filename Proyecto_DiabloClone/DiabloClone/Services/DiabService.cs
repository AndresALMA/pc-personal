using DiabloClone.Repositories;

namespace DiabloClone.Services
{
    public class DiabService :IDiabService
    {
        private readonly IDiabRepository _repo;
        public DiabService(IDiabRepository repo)
        {
                _repo = repo;
        }
    }
}
