using Microsoft.EntityFrameworkCore;
using V_CoachBoard.Models;

namespace V_CoachBoard.Data
{
    public class VolleyballContext : DbContext
    {
        public VolleyballContext(DbContextOptions<VolleyballContext> options)
            : base(options)
        {
        }
    }
}
