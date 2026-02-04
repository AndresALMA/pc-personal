using DiabloClone.Models;

namespace DiabloClone.Repositories
{
    public class DiabRepository : IDiabRepository
    {
        private readonly DiabloCloneContext _context;
        public DiabRepository(DiabloCloneContext context)
        {
                _context = context;
        }
    }
}
