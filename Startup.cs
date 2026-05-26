using Microsoft.Owin;
using Owin;

[assembly: OwinStartupAttribute(typeof(ScalaPharmacy.Startup))]
namespace ScalaPharmacy
{
    public partial class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            ConfigureAuth(app);
        }
    }
}
